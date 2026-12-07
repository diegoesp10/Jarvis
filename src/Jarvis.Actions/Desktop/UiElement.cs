namespace Jarvis.Actions.Desktop;

internal sealed record UiElement(int Id, string Role, string Name, string? Value, UiStates States)
{
    public bool Is(UiStates state) => States.HasFlag(state);
}
