using NAudio.CoreAudioApi;

namespace Jarvis.Infrastructure.Audio;

internal static class AudioDevices
{
    public static MMDevice Resolve(DataFlow flow, string? nameFragment)
    {
        using var enumerator = new MMDeviceEnumerator();
        if (string.IsNullOrWhiteSpace(nameFragment))
            return enumerator.GetDefaultAudioEndpoint(flow, Role.Console);

        var devices = enumerator.EnumerateAudioEndPoints(flow, DeviceState.Active).ToList();
        var match = devices.FirstOrDefault(d => d.FriendlyName.Contains(nameFragment, StringComparison.OrdinalIgnoreCase));
        var available = string.Join(" | ", devices.Select(d => d.FriendlyName));

        foreach (var device in devices.Where(d => d != match))
            device.Dispose();

        return match ?? throw new InvalidOperationException(
            $"No active {flow} device matches '{nameFragment}'. Available: {available}.");
    }
}
