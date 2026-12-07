using System.Text.RegularExpressions;
using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Conditions;
using FlaUI.Core.Definitions;
using FlaUI.Core.Identifiers;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Desktop;

internal sealed partial class FlaUiDesktop
{
    private const int MaxShown = 150;
    private const int MaxTextLength = 80;
    private const int WarmUpThreshold = 30;

    private static readonly TimeSpan AccessibilityWarmUp = TimeSpan.FromMilliseconds(800);

    private static readonly ControlType[] RelevantTypes =
    [
        ControlType.Button, ControlType.CheckBox, ControlType.ComboBox, ControlType.Edit, ControlType.Hyperlink,
        ControlType.ListItem, ControlType.MenuItem, ControlType.RadioButton, ControlType.Slider, ControlType.Spinner,
        ControlType.SplitButton, ControlType.TabItem, ControlType.TreeItem, ControlType.DataItem, ControlType.Text,
        ControlType.Document,
    ];

    public Task<AppSnapshot> InspectAsync(DesktopWindow window, string? filter, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var root = RootOf(window);
            await BringToFrontAsync(window, ct);
            var found = Collect(root);
            if (window.WakesAccessibilityLazily && found.Count < WarmUpThreshold)
            {
                await Task.Delay(AccessibilityWarmUp, ct);
                found = Collect(root);
            }

            var snapshot = new Snapshot(window, found);
            current = snapshot;
            return Present(snapshot, filter);
        }, ct);

    private static AppSnapshot Present(Snapshot snapshot, string? filter)
    {
        var wanted = string.IsNullOrWhiteSpace(filter) ? null : TextNormalization.WithoutAccents(filter.Trim());
        var matching = snapshot.Found.Select(found => found.Info).Where(element => wanted is null || Mentions(element, wanted)).ToList();
        return new AppSnapshot(snapshot.Window, [.. matching.Take(MaxShown)], Math.Max(0, matching.Count - MaxShown));
    }

    private static bool Mentions(UiElement element, string wanted) =>
        TextNormalization.WithoutAccents(element.Name).Contains(wanted, StringComparison.Ordinal)
        || (element.Value is { } value && TextNormalization.WithoutAccents(value).Contains(wanted, StringComparison.Ordinal));

    private List<Found> Collect(AutomationElement root)
    {
        var uia = automation.Value;
        var library = uia.PropertyLibrary;
        var expandable = uia.PatternLibrary.ExpandCollapsePattern.AvailabilityProperty
            ?? throw new InvalidOperationException("UI Automation does not report expand/collapse support.");
        var cache = NewCacheRequest();
        foreach (var property in RequestedProperties(library))
            cache.Add(property);

        cache.Add(expandable);

        var factory = uia.ConditionFactory;
        var relevant = new OrCondition(RelevantTypes.Select(type => (ConditionBase)factory.ByControlType(type)));
        var visible = new PropertyCondition(library.Element.IsOffscreen, false);

        List<Found> found = [];
        using (cache.Activate())
        {
            foreach (var element in root.FindAllDescendants(visible.And(relevant)))
            {
                if (Describe(element, library, expandable, found.Count + 1, found.LastOrDefault()?.Info.Name) is { } item)
                    found.Add(item);
            }
        }

        return found;
    }

    private static PropertyId[] RequestedProperties(IPropertyLibrary library) =>
    [
        library.Element.Name, library.Element.ControlType, library.Element.IsEnabled, library.Element.IsPassword,
        library.Element.HasKeyboardFocus, library.Element.BoundingRectangle, library.Value.Value,
        library.Toggle.ToggleState, library.ExpandCollapse.ExpandCollapseState, library.SelectionItem.IsSelected,
    ];

    private static Found? Describe(AutomationElement element, IPropertyLibrary library, PropertyId expandable, int id, string? previousName)
    {
        var properties = element.Properties;
        var type = properties.ControlType.ValueOrDefault;
        var name = Shorten(properties.Name.ValueOrDefault);
        var isPassword = properties.IsPassword.ValueOrDefault;
        var value = isPassword ? null : Shorten(Cached<string>(element, library.Value.Value)) is { Length: > 0 } text ? text : null;

        if (type == ControlType.Text && (name.Length == 0 || name == previousName))
            return null;
        if (name.Length == 0 && value is null && type is not (ControlType.Edit or ControlType.ComboBox))
            return null;

        var states = StatesOf(element, library, Cached<bool>(element, expandable), isPassword);
        var info = new UiElement(id, RoleOf(type), name, value, states);
        return new Found(element, info, properties.BoundingRectangle.ValueOrDefault);
    }

    private static UiStates StatesOf(AutomationElement element, IPropertyLibrary library, bool isExpandable, bool isPassword)
    {
        var properties = element.Properties;
        var states = UiStates.None;
        if (!properties.IsEnabled.ValueOrDefault)
            states |= UiStates.Disabled;
        if (properties.HasKeyboardFocus.ValueOrDefault)
            states |= UiStates.Focused;
        if (isPassword)
            states |= UiStates.Password;
        if (Cached<ToggleState>(element, library.Toggle.ToggleState) == ToggleState.On)
            states |= UiStates.Checked;
        if (Cached<bool>(element, library.SelectionItem.IsSelected))
            states |= UiStates.Selected;

        if (!isExpandable)
            return states;

        return states | Cached<ExpandCollapseState>(element, library.ExpandCollapse.ExpandCollapseState) switch
        {
            ExpandCollapseState.Expanded => UiStates.Expanded,
            ExpandCollapseState.Collapsed => UiStates.Collapsed,
            _ => UiStates.None,
        };
    }

    private static T? Cached<T>(AutomationElement element, PropertyId property) =>
        element.FrameworkAutomationElement.TryGetPropertyValue(property, out var value) && value is T typed ? typed : default;

    private static string RoleOf(ControlType type) => type switch
    {
        ControlType.Button => "button",
        ControlType.CheckBox => "checkbox",
        ControlType.ComboBox => "combobox",
        ControlType.Edit => "field",
        ControlType.Hyperlink => "link",
        ControlType.ListItem => "list item",
        ControlType.MenuItem => "menu item",
        ControlType.RadioButton => "radio",
        ControlType.Slider => "slider",
        ControlType.Spinner => "spinner",
        ControlType.SplitButton => "split button",
        ControlType.TabItem => "tab",
        ControlType.TreeItem => "tree item",
        ControlType.DataItem => "row",
        ControlType.Document => "document",
        _ => "text",
    };

    private static string Shorten(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var single = Whitespace().Replace(text, " ").Trim();
        return single.Length <= MaxTextLength ? single : string.Concat(single.AsSpan(0, MaxTextLength - 1), "…");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
