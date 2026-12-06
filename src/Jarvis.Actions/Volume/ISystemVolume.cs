namespace Jarvis.Actions.Volume;

internal interface ISystemVolume
{
    VolumeState Read();

    void SetLevel(int percent);

    void SetMuted(bool muted);
}
