namespace Jarvis.Actions.Applications;

internal interface IRunningApps
{
    IReadOnlyList<RunningApp> List();

    bool Close(int processId);
}
