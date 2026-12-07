using System.Text.Json;
using System.Text.Json.Serialization;
using Jarvis.Core.Speech.Speakers;

namespace Jarvis.Infrastructure.SpeakerRecognition;

internal sealed record Voiceprint(
    string Model,
    DateTimeOffset EnrolledAt,
    string? Capture = null,
    float? Threshold = null,
    IReadOnlyList<VoiceTemplate>? Templates = null,
    float[]? Embedding = null)
{
    [JsonIgnore]
    public IReadOnlyList<VoiceTemplate> AllTemplates =>
        Templates is { Count: > 0 } templates ? templates
        : Embedding is { } legacy ? [new VoiceTemplate(legacy, VoiceSampleSource.Enrolled, EnrolledAt)]
        : [];
}

internal sealed class VoiceprintFile(string path)
{
    public Voiceprint? Load()
    {
        if (!File.Exists(path))
            return null;

        using var stream = File.OpenRead(path);
        return JsonSerializer.Deserialize(stream, VoiceprintJson.Default.Voiceprint);
    }

    public void Save(Voiceprint voiceprint)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(voiceprint, VoiceprintJson.Default.Voiceprint));
        File.Move(temporary, path, overwrite: true);
    }
}

[JsonSourceGenerationOptions(WriteIndented = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Voiceprint))]
internal sealed partial class VoiceprintJson : JsonSerializerContext;
