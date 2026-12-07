using System.Diagnostics;
using System.Drawing;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Capturing;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using Jarvis.Actions.Imaging;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Desktop;

internal sealed partial class FlaUiDesktop
{
    private const string PasswordRefusal = "Jarvis never types into password fields. Diego types his passwords himself.";
    private const double PlayerBarShare = 0.8;

    private static readonly TimeSpan KeySettle = TimeSpan.FromMilliseconds(80);
    private static readonly TimeSpan RepaintDelay = TimeSpan.FromMilliseconds(300);
    private static readonly TimeSpan PlayPollInterval = TimeSpan.FromMilliseconds(700);
    private static readonly string[] PlayWords = ["reproducir", "play"];

    public Task<UiElement?> FocusedAsync(CancellationToken ct) =>
        RunAsync(() =>
        {
            if (automation.Value.FocusedElement() is not { } focused)
                return Task.FromResult<UiElement?>(null);

            var properties = focused.Properties;
            var states = properties.IsPassword.ValueOrDefault ? UiStates.Password : UiStates.None;
            return Task.FromResult<UiElement?>(
                new UiElement(0, RoleOf(properties.ControlType.ValueOrDefault), Shorten(properties.Name.ValueOrDefault), null, states));
        }, ct);

    public Task ClickAsync(int id, ClickKind kind, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var (snapshot, found) = Resolve(id);
            await BringToFrontAsync(snapshot.Window, ct);
            await RespondAsync(() => Click(found.Element, kind), ct);
        }, ct);

    public Task TypeAsync(int? id, string text, bool replace, bool submit, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if (id is { } elementId)
            {
                var (snapshot, found) = Resolve(elementId);
                if (found.Info.Is(UiStates.Password))
                    throw new DesktopException(PasswordRefusal);

                await EnsureInFrontAsync(snapshot.Window, ct);
                await RespondAsync(() => found.Element.Focus(), ct);
            }
            else
            {
                await EnsureInFrontAsync(RequireTarget(), ct);
            }

            await Task.Delay(KeySettle, ct);
            if (automation.Value.FocusedElement()?.Properties.IsPassword.ValueOrDefault == true)
                throw new DesktopException(PasswordRefusal);

            if (replace)
                Keyboard.TypeSimultaneously(VirtualKeyShort.CONTROL, VirtualKeyShort.KEY_A);

            Keyboard.Type(text);
            if (submit)
            {
                await Task.Delay(KeySettle, ct);
                Keyboard.Type(VirtualKeyShort.ENTER);
            }
        }, ct);

    public Task PressAsync(IReadOnlyList<KeyChord> chords, CancellationToken ct) =>
        RunAsync(async () =>
        {
            await EnsureInFrontAsync(RequireTarget(), ct);
            foreach (var chord in chords)
            {
                Keyboard.TypeSimultaneously([.. chord.Keys]);
                await Task.Delay(KeySettle, ct);
            }
        }, ct);

    public Task ScrollAsync(int? id, ScrollDirection direction, int times, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var window = id is { } elementId ? Resolve(elementId).Snapshot.Window : RequireTarget();
            var area = id is { } target ? Resolve(target).Found.Bounds : RootOf(window).BoundingRectangle;
            await EnsureInFrontAsync(window, ct);
            Mouse.MoveTo(new Point(area.X + (area.Width / 2), area.Y + (area.Height / 2)));
            switch (direction)
            {
                case ScrollDirection.Up or ScrollDirection.Down:
                    Mouse.Scroll(direction == ScrollDirection.Up ? times : -times);
                    break;
                default:
                    Mouse.HorizontalScroll(direction == ScrollDirection.Right ? times : -times);
                    break;
            }
        }, ct);

    public Task<byte[]> CaptureAsync(DesktopWindow? window, CancellationToken ct) =>
        RunAsync(async () =>
        {
            if ((window ?? Target) is not { } target)
            {
                using var screen = Capture.MainScreen();
                return PngEncoder.Encode(screen.Bitmap);
            }

            var root = RootOf(target);
            await BringToFrontAsync(target, ct);
            await Task.Delay(RepaintDelay, ct);
            using var image = Capture.Element(root);
            return PngEncoder.Encode(image.Bitmap);
        }, ct);

    public Task<bool> PressPlayAsync(DesktopWindow window, TimeSpan timeout, CancellationToken ct) =>
        RunAsync(async () =>
        {
            var root = RootOf(window);
            var waited = Stopwatch.StartNew();
            while (waited.Elapsed < timeout)
            {
                var bounds = root.BoundingRectangle;
                if (Collect(root).FirstOrDefault(found => IsPlayButton(found, bounds)) is { } play)
                {
                    await BringToFrontAsync(window, ct);
                    await RespondAsync(() => Activate(play.Element), ct);
                    return true;
                }

                await Task.Delay(PlayPollInterval, ct);
            }

            return false;
        }, ct);

    private static bool IsPlayButton(Found found, Rectangle window) =>
        found.Info.Role == "button"
        && found.Bounds.Top < window.Top + (window.Height * PlayerBarShare)
        && TextNormalization.WithoutAccents(found.Info.Name).Split(' ', 2)[0] is var first
        && PlayWords.Contains(first);

    private static void Click(AutomationElement element, ClickKind kind)
    {
        switch (kind)
        {
            case ClickKind.DoubleClick:
                element.DoubleClick();
                break;
            case ClickKind.RightClick:
                element.RightClick();
                break;
            default:
                Activate(element);
                break;
        }
    }

    private static void Activate(AutomationElement element)
    {
        var patterns = element.Patterns;
        if (patterns.Invoke.TryGetPattern(out var invoke))
            invoke.Invoke();
        else if (patterns.Toggle.TryGetPattern(out var toggle))
            toggle.Toggle();
        else if (patterns.SelectionItem.TryGetPattern(out var selection))
            selection.Select();
        else if (patterns.ExpandCollapse.TryGetPattern(out var expandCollapse))
            Toggle(expandCollapse);
        else
            element.Click();
    }

    private static void Toggle(FlaUI.Core.Patterns.IExpandCollapsePattern pattern)
    {
        if (pattern.ExpandCollapseState.Value == ExpandCollapseState.Collapsed)
            pattern.Expand();
        else
            pattern.Collapse();
    }
}
