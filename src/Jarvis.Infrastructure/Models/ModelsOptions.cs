using System.ComponentModel.DataAnnotations;

namespace Jarvis.Infrastructure.Models;

public sealed class ModelsOptions
{
    public const string SectionName = "Jarvis:Models";

    [Required]
    public string RootPath { get; set; } = string.Empty;

    public string Resolve(string path) =>
        Path.GetFullPath(path, Path.GetFullPath(RootPath, AppContext.BaseDirectory));
}
