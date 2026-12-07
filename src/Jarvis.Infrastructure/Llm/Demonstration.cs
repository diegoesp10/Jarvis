namespace Jarvis.Infrastructure.Llm;

public sealed class Demonstration
{
    public string Request { get; set; } = string.Empty;

    public string? Tool { get; set; }

    public Dictionary<string, string> Arguments { get; set; } = [];

    public string? Result { get; set; }

    public string Reply { get; set; } = string.Empty;
}
