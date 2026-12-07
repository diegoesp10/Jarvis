namespace Jarvis.Actions.Desktop;

[Flags]
internal enum UiStates
{
    None = 0,
    Disabled = 1,
    Focused = 2,
    Checked = 4,
    Selected = 8,
    Expanded = 16,
    Collapsed = 32,
    Password = 64,
}
