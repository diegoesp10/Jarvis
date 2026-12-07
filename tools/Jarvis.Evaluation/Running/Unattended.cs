using Jarvis.Core.Audio;
using Jarvis.Core.Tools;

namespace Jarvis.Evaluation.Running;

internal sealed class Unattended : IUserConfirmation, IVoiceRecorder
{
    private static readonly Unattended Nobody = new();

    public static ToolContext Context { get; } = new(Nobody, Nobody);

    public Task<bool> ConfirmAsync(string question, CancellationToken ct) => Task.FromResult(false);

    public Task<AudioClip?> RecordAsync(string prompt, CancellationToken ct) => Task.FromResult<AudioClip?>(null);
}
