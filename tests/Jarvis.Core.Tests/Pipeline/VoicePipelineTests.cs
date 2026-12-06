using Jarvis.Core.Conversation;
using Jarvis.Core.Pipeline;
using Jarvis.Core.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jarvis.Core.Tests.Pipeline;

public sealed class VoicePipelineTests
{
    private const string Acknowledgement = "¿Sí?";

    private readonly ManualTimeProvider time = new();
    private readonly ScriptedConversation conversation = new("Son las ", "diez y media. ", "¿Algo más?");
    private readonly RecordingTextToSpeech textToSpeech = new();
    private readonly RecordingSpeaker speaker = new();
    private readonly AssistantActivity activity = new();

    [Fact]
    public async Task Request_said_with_the_wake_word_is_answered_sentence_by_sentence()
    {
        var microphone = new ScriptedMicrophone([Frames.Of(Frames.Silence), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Oye Jarvis, ¿qué hora es?");

        var states = await RunUntilMicrophoneIsExhaustedAsync(microphone, speechToText, conversation);

        Assert.Equal(["¿qué hora es?"], conversation.Questions);
        Assert.Equal(["Son las diez y media.", "¿Algo más?"], textToSpeech.Texts);
        Assert.Equal(2, speaker.Played);
        Assert.Equal(
            [AssistantState.WaitingForWakeWord, AssistantState.Thinking, AssistantState.Speaking,
             AssistantState.WaitingForWakeWord, AssistantState.Idle],
            states);
    }

    [Fact]
    public async Task Bare_wake_word_is_acknowledged_and_the_next_utterance_is_the_request()
    {
        var microphone = new ScriptedMicrophone(
            [Frames.Of(Frames.EndOfSpeech)],
            [Frames.Of(Frames.Silence), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Jarvis.", "¿Qué hora es?");

        var states = await RunUntilMicrophoneIsExhaustedAsync(microphone, speechToText, conversation);

        Assert.Equal(["¿Qué hora es?"], conversation.Questions);
        Assert.Equal([Acknowledgement, "Son las diez y media.", "¿Algo más?"], textToSpeech.Texts);
        Assert.Equal(
            [AssistantState.WaitingForWakeWord, AssistantState.Speaking, AssistantState.Listening, AssistantState.Thinking,
             AssistantState.Speaking, AssistantState.WaitingForWakeWord, AssistantState.Idle],
            states);
    }

    [Fact]
    public async Task Speech_without_the_wake_word_is_ignored()
    {
        var microphone = new ScriptedMicrophone([Frames.Of(Frames.EndOfSpeech), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Hola mamá.", "¿Qué tal el día?");

        var states = await RunUntilMicrophoneIsExhaustedAsync(microphone, speechToText, conversation);

        Assert.Equal(2, speechToText.Calls);
        Assert.Empty(conversation.Questions);
        Assert.Empty(textToSpeech.Texts);
        Assert.Equal([AssistantState.WaitingForWakeWord, AssistantState.Idle], states);
    }

    [Fact]
    public async Task Silence_after_a_bare_wake_word_goes_back_to_sleep()
    {
        var microphone = new ScriptedMicrophone(
            [Frames.Of(Frames.EndOfSpeech)],
            [Frames.Of(Frames.Silence), Frames.Of(Frames.Silence), Frames.Of(Frames.Silence)])
        {
            OnFrame = () => time.Advance(TimeSpan.FromSeconds(2)),
        };
        var speechToText = new ScriptedSpeechToText("Jarvis");

        var states = await RunUntilMicrophoneIsExhaustedAsync(
            microphone, speechToText, conversation, listenTimeout: TimeSpan.FromSeconds(3));

        Assert.Equal(1, speechToText.Calls);
        Assert.Empty(conversation.Questions);
        Assert.Equal(
            [AssistantState.WaitingForWakeWord, AssistantState.Speaking, AssistantState.Listening,
             AssistantState.WaitingForWakeWord, AssistantState.Idle],
            states);
    }

    [Fact]
    public async Task Follow_up_question_needs_no_wake_word()
    {
        var microphone = new ScriptedMicrophone(
            [Frames.Of(Frames.EndOfSpeech)],
            [Frames.Of(Frames.Silence), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?", "¿Y en Tokio?");

        await RunUntilMicrophoneIsExhaustedAsync(
            microphone, speechToText, conversation, followUpWindow: TimeSpan.FromSeconds(6));

        Assert.Equal(["¿qué hora es?", "¿Y en Tokio?"], conversation.Questions);
    }

    [Theory]
    [InlineData("Sí, hazlo.", "Apagando.")]
    [InlineData("No, déjalo.", "De acuerdo, no lo apago.")]
    public async Task Tools_can_ask_the_user_to_confirm_by_voice(string answer, string reply)
    {
        var microphone = new ScriptedMicrophone(
            [Frames.Of(Frames.EndOfSpeech)],
            [Frames.Of(Frames.Silence), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Jarvis, apaga el ordenador.", answer);
        List<TranscriptLine> transcript = [];
        activity.TranscriptAdded += (_, line) => transcript.Add(line);

        await RunUntilMicrophoneIsExhaustedAsync(
            microphone, speechToText, new ConfirmingConversation("¿Seguro que quieres apagar el ordenador?"));

        Assert.Equal(["¿Seguro que quieres apagar el ordenador?", reply], textToSpeech.Texts);
        Assert.Equal(
            [new(Speaker.User, "apaga el ordenador."), new(Speaker.Assistant, "¿Seguro que quieres apagar el ordenador?"),
             new(Speaker.User, answer), new(Speaker.Assistant, reply)],
            transcript);
    }

    [Fact]
    public async Task Reply_markers_set_the_tone_and_are_not_spoken()
    {
        var microphone = new ScriptedMicrophone([Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Jarvis, he aprobado el examen.");
        List<ConversationTone> tones = [];
        activity.ToneChanged += (_, tone) => tones.Add(tone);

        await RunUntilMicrophoneIsExhaustedAsync(
            microphone, speechToText, new ScriptedConversation("🟢 ¡Enhorabuena! ", "Te lo has ganado."));

        Assert.Equal(["¡Enhorabuena!", "Te lo has ganado."], textToSpeech.Texts);
        Assert.Equal([ConversationTone.Positive, ConversationTone.Neutral], tones);
    }

    [Fact]
    public async Task Asking_for_confirmation_turns_the_tone_to_alert()
    {
        var microphone = new ScriptedMicrophone(
            [Frames.Of(Frames.EndOfSpeech)],
            [Frames.Of(Frames.Silence), Frames.Of(Frames.EndOfSpeech)]);
        var speechToText = new ScriptedSpeechToText("Jarvis, apaga el ordenador.", "Sí.");
        List<ConversationTone> tones = [];
        activity.ToneChanged += (_, tone) => tones.Add(tone);

        await RunUntilMicrophoneIsExhaustedAsync(
            microphone, speechToText, new ConfirmingConversation("¿Seguro que quieres apagar el ordenador?"));

        Assert.Equal(ConversationTone.Alert, tones[0]);
    }

    private async Task<List<AssistantState>> RunUntilMicrophoneIsExhaustedAsync(
        ScriptedMicrophone microphone,
        ScriptedSpeechToText speechToText,
        IConversationEngine engine,
        TimeSpan? listenTimeout = null,
        TimeSpan? followUpWindow = null)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        microphone.Exhausted = cts.Cancel;

        var options = new PipelineOptions
        {
            WakeWords = ["Jarvis"],
            WakeAcknowledgement = Acknowledgement,
            ListenTimeout = listenTimeout ?? TimeSpan.FromSeconds(8),
            FollowUpWindow = followUpWindow ?? TimeSpan.Zero,
        };
        var pipeline = new VoicePipeline(
            microphone,
            new TaggedVoiceActivityDetector(),
            speechToText,
            engine,
            textToSpeech,
            speaker,
            activity,
            Options.Create(options),
            time,
            NullLogger<VoicePipeline>.Instance);

        List<AssistantState> states = [];
        activity.StateChanged += (_, state) => states.Add(state);

        await pipeline.RunAsync(cts.Token);
        return states;
    }
}
