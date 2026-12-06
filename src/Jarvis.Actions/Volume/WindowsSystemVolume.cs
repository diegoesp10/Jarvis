using NAudio.CoreAudioApi;

namespace Jarvis.Actions.Volume;

internal sealed class WindowsSystemVolume : ISystemVolume
{
    public VolumeState Read() =>
        Use(endpoint => new VolumeState((int)MathF.Round(endpoint.MasterVolumeLevelScalar * 100f), endpoint.Mute));

    public void SetLevel(int percent) =>
        Use(endpoint => endpoint.MasterVolumeLevelScalar = Math.Clamp(percent, 0, 100) / 100f);

    public void SetMuted(bool muted) =>
        Use(endpoint => endpoint.Mute = muted);

    private static T Use<T>(Func<AudioEndpointVolume, T> action)
    {
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        return action(device.AudioEndpointVolume);
    }
}
