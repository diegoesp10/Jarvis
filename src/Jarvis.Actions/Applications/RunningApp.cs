namespace Jarvis.Actions.Applications;

internal sealed record RunningApp(int ProcessId, string DisplayName, IReadOnlyList<string> Names);
