using System.ComponentModel;
using Jarvis.Core.Audio;
using Jarvis.Core.Speech;
using Jarvis.Core.Tools;

namespace Jarvis.Actions.Voice;

internal sealed record LearnOwnerVoiceArguments(
    [Description("True to add new phrases to the voice already learned, when the user asks Jarvis to learn his voice better "
        + "or says it still confuses him, for example with music on. False to forget the old voice and learn it from scratch.")]
    bool AddToExisting = false);

internal sealed class LearnOwnerVoiceTool(ISpeakerVerifier speakers) : AssistantTool<LearnOwnerVoiceArguments>
{
    public const int RequiredPhrases = 5;
    public const int AttemptsPerPhrase = 2;

    public static readonly IReadOnlyList<string> Phrases =
    [
        "Jarvis, abre Chrome y busca qué tiempo hará mañana en mi ciudad.",
        "Jarvis, pon mi lista de música favorita y sube un poco el volumen.",
        "Hoy tengo muchas cosas que hacer en el ordenador, así que vamos a trabajar.",
        "Uno, dos, tres, cuatro, cinco, seis, siete, ocho, nueve y diez.",
        "Aquí mando yo, así que hazme caso solo a mí y a nadie más.",
        "Jarvis, ¿cuánta memoria y espacio en disco le queda a mi ordenador?",
        "El perro de San Roque no tiene rabo porque Ramón Ramírez se lo ha robado.",
        "Jarvis, para la música y dime qué tengo pendiente para esta tarde.",
    ];

    private const string Introduction = "Vamos a aprender tu voz: repite cada frase con tu voz de siempre.";

    public override string Name => "learn_owner_voice";

    public override string Description =>
        "Learns the owner's voice by asking him to repeat a few phrases, so Jarvis only obeys him and stops talking "
        + "as soon as he speaks. Use it when the user asks to learn, recognize, memorize or better learn his voice.";

    protected override async Task<string> ExecuteAsync(LearnOwnerVoiceArguments args, ToolContext context, CancellationToken ct)
    {
        if (!speakers.IsAvailable)
            return "Error: the speaker recognition model is not installed, so the voice cannot be learned.";

        List<AudioClip> samples = [];
        for (var index = 0; index < Phrases.Count; index++)
        {
            if (await RecordPhraseAsync(index, context.Voice, ct) is { } sample)
                samples.Add(sample);
        }

        if (samples.Count < RequiredPhrases)
            return $"Only heard {samples.Count} of {Phrases.Count} phrases clearly, so the voice was not learned. Suggest trying again somewhere quieter.";

        var mode = args.AddToExisting && speakers.IsEnrolled ? EnrollmentMode.Extend : EnrollmentMode.Replace;
        try
        {
            return Describe(mode, await speakers.EnrollAsync(samples, mode, ct));
        }
        catch (InvalidOperationException ex)
        {
            return $"The voice was not learned: {ex.Message}";
        }
    }

    private static async Task<AudioClip?> RecordPhraseAsync(int index, IVoiceRecorder voice, CancellationToken ct)
    {
        var phrase = $"Frase {index + 1} de {Phrases.Count}. Repite: {Phrases[index]}";
        var prompt = index == 0 ? $"{Introduction} {phrase}" : phrase;
        for (var attempt = 0; attempt < AttemptsPerPhrase; attempt++)
        {
            var sample = await voice.RecordAsync(prompt, ct);
            var issue = sample is null ? null : (VoiceSampleIssue?)VoiceSampleCheck.Inspect(sample);
            if (issue == VoiceSampleIssue.None)
                return sample;

            prompt = $"{Retry(issue)} Repite: {Phrases[index]}";
        }

        return null;
    }

    private static string Retry(VoiceSampleIssue? issue) => issue switch
    {
        VoiceSampleIssue.TooShort => "Se ha cortado.",
        VoiceSampleIssue.TooQuiet => "Te he oído muy bajo, acércate un poco al micrófono.",
        VoiceSampleIssue.Clipped => "Ha sonado saturado, aléjate un poco del micrófono.",
        _ => "No te he oído.",
    };

    private static string Describe(EnrollmentMode mode, EnrollmentResult result)
    {
        var discarded = result.Rejected > 0 ? $" ({result.Rejected} discarded because they sounded different)" : string.Empty;
        return mode == EnrollmentMode.Extend
            ? $"Added {result.Accepted} phrases{discarded} to the owner's voice, which now has {result.Samples} samples. Jarvis recognizes him better from now on."
            : $"Learned the owner's voice from {result.Accepted} phrases{discarded}. From now on only his voice is obeyed and he can interrupt by talking.";
    }
}
