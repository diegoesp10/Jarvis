using System.Text.Json;
using System.Text.Json.Serialization;

namespace Jarvis.Infrastructure.Audio;

internal sealed record DuckedSession(string InstanceId, string SessionId, float Original, float Lowered);

internal sealed class DuckedSessionsFile(string path)
{
    public IReadOnlyList<DuckedSession> Load()
    {
        if (!File.Exists(path))
            return [];

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize(stream, DuckedSessionsJson.Default.ListDuckedSession) ?? [];
    }

    public void Save(IReadOnlyList<DuckedSession> sessions)
    {
        if (sessions.Count == 0)
        {
            Delete();
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize([.. sessions], DuckedSessionsJson.Default.ListDuckedSession));
        File.Move(temporary, path, overwrite: true);
    }

    public void Delete() => File.Delete(path);
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(List<DuckedSession>))]
internal sealed partial class DuckedSessionsJson : JsonSerializerContext;
