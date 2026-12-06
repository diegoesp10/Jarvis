using Microsoft.Extensions.Options;

namespace Jarvis.Infrastructure.Models;

internal sealed class ModelPathValidator<TOptions> : IValidateOptions<TOptions>
    where TOptions : class, IModelOptions
{
    public ValidateOptionsResult Validate(string? name, TOptions options) =>
        File.Exists(options.ModelPath) || Directory.Exists(options.ModelPath)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{typeof(TOptions).Name}: model not found at '{options.ModelPath}'.");
}
