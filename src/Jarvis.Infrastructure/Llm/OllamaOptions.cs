using System.ComponentModel.DataAnnotations;

namespace Jarvis.Infrastructure.Llm;

public sealed class OllamaOptions
{
    public const string SectionName = "Jarvis:Ollama";

    [Required]
    public Uri Endpoint { get; set; } = new("http://localhost:11434");

    [Required]
    public string Model { get; set; } = "qwen3.5:9b";

    public bool Think { get; set; }

    [Required]
    public string SystemPrompt { get; set; } = string.Empty;

    [Range(0.0, 2.0)]
    public float? Temperature { get; set; }

    [Range(0.0, 1.0)]
    public float? TopP { get; set; }

    [Required, RegularExpression(@"^(0|-?\d+(ms|s|m|h))$")]
    public string KeepAlive { get; set; } = "30m";

    [Range(0, 100)]
    public int MaxHistoryTurns { get; set; } = 10;

    [Range(1, 20)]
    public int MaxToolRounds { get; set; } = 5;
}
