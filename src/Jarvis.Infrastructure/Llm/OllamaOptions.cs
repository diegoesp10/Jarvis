using System.ComponentModel.DataAnnotations;

namespace Jarvis.Infrastructure.Llm;

public sealed class OllamaOptions
{
    public const string SectionName = "Jarvis:Ollama";

    [Required]
    public Uri Endpoint { get; set; } = new("http://localhost:11434");

    public string? ExecutablePath { get; set; }

    [Range(typeof(TimeSpan), "00:00:05", "00:05:00")]
    public TimeSpan StartupTimeout { get; set; } = TimeSpan.FromSeconds(30);

    [Required]
    public string Model { get; set; } = "gemma4:12b";

    public string? VisionModel { get; set; }

    public bool Think { get; set; }

    [Required]
    public string SystemPrompt { get; set; } = string.Empty;

    public List<Demonstration> Demonstrations { get; set; } = [];

    [Range(0.0, 2.0)]
    public float? Temperature { get; set; }

    [Range(0.0, 1.0)]
    public float? TopP { get; set; }

    [Range(2048, 262_144)]
    public int? ContextLength { get; set; }

    [Required, RegularExpression(@"^(0|-?\d+(ms|s|m|h))$")]
    public string KeepAlive { get; set; } = "30m";

    [Range(0, 100)]
    public int MaxHistoryTurns { get; set; } = 10;

    [Range(1, 40)]
    public int MaxToolRounds { get; set; } = 15;
}
