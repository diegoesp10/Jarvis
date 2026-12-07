using Jarvis.Core.Conversation;
using Jarvis.Core.Pipeline;
using Jarvis.Core.Speech;
using Jarvis.Core.Tests.Fakes;
using Microsoft.Extensions.Options;

namespace Jarvis.Core.Tests.Pipeline;

public sealed class VoicePipelineTests
{
    private const string Acknowledgement = "¿Sí?";
    private const string FailureMessage = "Lo siento, algo ha fallado.";

    private readonly ManualTimeProvider time = new();
    private readonly ScriptedConversation conversation = new("Son las ", "diez y media. ", "¿Algo más?");
    private readonly ScriptedConversation longStory = new("Te cuento una historia muy larga. ", "Y sigue y sigue.");
    private readonly RecordingTextToSpeech textToSpeech = new();
    private readonly AssistantActivity activity = new();
    private readonly RecordingDucker ducker = new();
    private readonly ErrorCollectingLogger<Hearing> hearingLog = new();
    private readonly ErrorCollectingLogger<VoicePipeline> pipelineLog = new();

    [Fact]
    public async Task Request_said_with_the_wake_word_is_answered_sentence_by_sentence()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Oye Jarvis, ¿qué hora es?");
        var speaker = new RecordingSpeaker();

        var states = await RunAsync(microphone, speechToText, conversation, speaker: speaker);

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
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.Silence, Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis.", "¿Qué hora es?");

        var states = await RunAsync(microphone, speechToText, conversation);

        Assert.Equal(["¿Qué hora es?"], conversation.Questions);
        Assert.Equal([Acknowledgement, "Son las diez y media.", "¿Algo más?"], textToSpeech.Texts);
        Assert.Equal(
            [AssistantState.WaitingForWakeWord, AssistantState.Speaking, AssistantState.Listening, AssistantState.Thinking,
             AssistantState.Speaking, AssistantState.WaitingForWakeWord, AssistantState.Idle],
            states);
    }

    [Fact]
    public async Task Asking_to_start_afresh_clears_the_conversation_without_asking_the_model()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, empieza de cero.");

        await RunAsync(microphone, speechToText, conversation);

        Assert.Equal(1, conversation.Resets);
        Assert.Empty(conversation.Questions);
        Assert.Equal(["Vale, empezamos de cero."], textToSpeech.Texts);
    }

    [Fact]
    public async Task Speech_without_the_wake_word_is_ignored()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.EndOfSpeech);
        var speechToText = new ScriptedSpeechToText("Hola mamá.", "¿Qué tal el día?");

        var states = await RunAsync(microphone, speechToText, conversation);

        Assert.Equal(2, speechToText.Calls);
        Assert.Empty(conversation.Questions);
        Assert.Empty(textToSpeech.Texts);
        Assert.Equal([AssistantState.WaitingForWakeWord, AssistantState.Idle], states);
    }

    [Fact]
    public async Task Silence_after_a_bare_wake_word_goes_back_to_sleep()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.Silence, Mic.Silence, Mic.Silence);
        microphone.OnFrame = () => time.Advance(TimeSpan.FromSeconds(2));
        var speechToText = new ScriptedSpeechToText("Jarvis");

        var states = await RunAsync(microphone, speechToText, conversation, listenTimeout: TimeSpan.FromSeconds(3));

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
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.Silence, Mic.EndOfSpeech,
            Mic.Until(AssistantState.Listening));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?", "¿Y en Tokio?");

        await RunAsync(microphone, speechToText, conversation, followUpWindow: TimeSpan.FromSeconds(6));

        Assert.Equal(["¿qué hora es?", "¿Y en Tokio?"], conversation.Questions);
    }

    [Fact]
    public async Task Saying_stop_as_a_follow_up_ends_the_conversation_without_asking_the_model()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?", "Vale, para.");

        await RunAsync(microphone, speechToText, conversation, followUpWindow: TimeSpan.FromSeconds(6));

        Assert.Equal(["¿qué hora es?"], conversation.Questions);
    }

    [Theory]
    [InlineData("Sí, hazlo.", "Apagando.")]
    [InlineData("No, déjalo.", "De acuerdo, no lo apago.")]
    public async Task Tools_can_ask_the_user_to_confirm_by_voice(string answer, string reply)
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.Silence, Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, apaga el ordenador.", answer);
        List<TranscriptLine> transcript = [];
        activity.TranscriptAdded += (_, line) => transcript.Add(line);

        await RunAsync(microphone, speechToText, new ConfirmingConversation("¿Seguro que quieres apagar el ordenador?"));

        Assert.Equal(["¿Seguro que quieres apagar el ordenador?", reply], textToSpeech.Texts);
        Assert.Equal(
            [new(Speaker.User, "apaga el ordenador."), new(Speaker.Assistant, "¿Seguro que quieres apagar el ordenador?"),
             new(Speaker.User, answer), new(Speaker.Assistant, reply)],
            transcript);
    }

    [Fact]
    public async Task Tools_can_record_the_users_voice_even_before_it_is_known()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.StrangerEndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, aprende mi voz.", "Hola, soy Diego.");
        var recorder = new RecordingVoiceConversation("Repite: hola, soy Diego.");

        await RunAsync(microphone, speechToText, recorder, speakers: new TaggedSpeakers(enrolled: true));

        Assert.NotNull(recorder.Recorded);
        Assert.Equal(["Repite: hola, soy Diego.", "Grabado."], textToSpeech.Texts);
    }

    [Fact]
    public async Task Reply_markers_set_the_tone_and_are_not_spoken()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, he aprobado el examen.");
        List<ConversationTone> tones = [];
        activity.ToneChanged += (_, tone) => tones.Add(tone);

        await RunAsync(microphone, speechToText, new ScriptedConversation("🟢 ¡Enhorabuena! ", "Te lo has ganado."));

        Assert.Equal(["¡Enhorabuena!", "Te lo has ganado."], textToSpeech.Texts);
        Assert.Equal([ConversationTone.Positive, ConversationTone.Neutral], tones);
    }

    [Fact]
    public async Task Asking_for_confirmation_turns_the_tone_to_alert()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Listening), Mic.Silence, Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, apaga el ordenador.", "Sí.");
        List<ConversationTone> tones = [];
        activity.ToneChanged += (_, tone) => tones.Add(tone);

        await RunAsync(microphone, speechToText, new ConfirmingConversation("¿Seguro que quieres apagar el ordenador?"));

        Assert.Equal(ConversationTone.Alert, tones[0]);
    }

    [Fact]
    public async Task Owner_talking_over_the_reply_silences_it_and_is_heard_as_the_next_request()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Speaking), Mic.Speech, Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, cuéntame algo.", "Mejor pon música.");
        var speaker = new RecordingSpeaker(holdFirst: 1);

        await RunAsync(microphone, speechToText, longStory, new TaggedSpeakers(enrolled: true), speaker);

        Assert.Equal(1, speaker.Interrupted);
        Assert.Equal(["cuéntame algo.", "Mejor pon música."], longStory.Questions);
        Assert.Equal(
            ["Te cuento una historia muy larga.", "Te cuento una historia muy larga.", "Y sigue y sigue."],
            textToSpeech.Texts);
    }

    [Fact]
    public async Task Other_voices_and_jarvis_own_echo_do_not_interrupt_the_reply()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Speaking), Mic.StrangerSpeech, Mic.StrangerEndOfSpeech);
        var speechToText = new ScriptedSpeechToText("Jarvis, cuéntame algo.");
        var speaker = new RecordingSpeaker(holdFirst: 1);

        await RunAsync(microphone, speechToText, longStory, new TaggedSpeakers(enrolled: true), speaker);

        Assert.Equal(1, speechToText.Calls);
        Assert.Equal(["cuéntame algo."], longStory.Questions);
        Assert.Equal(["Te cuento una historia muy larga."], textToSpeech.Texts);
    }

    [Fact]
    public async Task Without_a_known_voice_saying_jarvis_stop_silences_the_reply()
    {
        var microphone = Microphone(
            Mic.EndOfSpeech, Mic.Until(AssistantState.Speaking), Mic.EndOfSpeech,
            Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, cuéntame algo.", "Jarvis, para.");
        var speaker = new RecordingSpeaker(holdFirst: 1);

        await RunAsync(microphone, speechToText, longStory, speaker: speaker);

        Assert.Equal(1, speaker.Interrupted);
        Assert.Equal(["cuéntame algo."], longStory.Questions);
        Assert.Equal(["Te cuento una historia muy larga."], textToSpeech.Texts);
    }

    [Fact]
    public async Task Without_a_known_voice_speech_that_does_not_address_jarvis_is_ignored_while_he_talks()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.Speaking), Mic.EndOfSpeech);
        var speechToText = new ScriptedSpeechToText("Jarvis, cuéntame algo.", "Te cuento una historia muy larga.");
        var speaker = new RecordingSpeaker(holdFirst: 1);

        await RunAsync(microphone, speechToText, longStory, speaker: speaker);

        Assert.Equal(2, speechToText.Calls);
        Assert.Equal(["cuéntame algo."], longStory.Questions);
    }

    [Fact]
    public async Task A_stranger_cannot_wake_jarvis_once_the_owners_voice_is_known()
    {
        var microphone = Microphone(Mic.StrangerEndOfSpeech);
        var speechToText = new ScriptedSpeechToText("Jarvis, apaga el ordenador.");

        await RunAsync(microphone, speechToText, conversation, new TaggedSpeakers(enrolled: true));

        Assert.Equal(0, speechToText.Calls);
        Assert.Empty(conversation.Questions);
    }

    [Fact]
    public async Task A_failed_turn_is_told_out_loud_and_reported()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?");
        var problems = RecordProblems();
        var tones = RecordTones();

        await RunAsync(microphone, speechToText, new FailingConversation(new InvalidOperationException("boom")), failing: true);

        Assert.Equal([FailureMessage], textToSpeech.Texts);
        Assert.Equal([FailureMessage], problems);
        Assert.Contains(ConversationTone.Alert, tones);
    }

    [Fact]
    public async Task An_unavailable_brain_says_why()
    {
        const string reason = "No consigo arrancar Ollama, así que ahora mismo no puedo pensar.";
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?");
        var problems = RecordProblems();
        var failure = new AssistantUnavailableException(reason, new HttpRequestException("refused"));

        await RunAsync(microphone, speechToText, new FailingConversation(failure), failing: true);

        Assert.Equal([reason], textToSpeech.Texts);
        Assert.Equal([reason], problems);
    }

    [Fact]
    public async Task Other_apps_are_quieter_only_while_jarvis_is_in_a_conversation()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?");
        List<(AssistantState State, bool Ducked)> states = [];
        activity.StateChanged += (_, state) => states.Add((state, ducker.IsDucked));

        await RunAsync(microphone, speechToText, conversation);

        Assert.Equal(1, ducker.Ducks);
        Assert.Equal(
            [(AssistantState.WaitingForWakeWord, false), (AssistantState.Thinking, true), (AssistantState.Speaking, true),
             (AssistantState.WaitingForWakeWord, false), (AssistantState.Idle, false)],
            states);
    }

    [Fact]
    public async Task Speech_without_the_wake_word_leaves_other_apps_alone()
    {
        var microphone = Microphone(Mic.EndOfSpeech);

        await RunAsync(microphone, new ScriptedSpeechToText("Pon la tele."), conversation);

        Assert.Equal(0, ducker.Ducks);
    }

    [Fact]
    public async Task A_failure_is_told_before_other_apps_get_their_volume_back()
    {
        var microphone = Microphone(Mic.EndOfSpeech, Mic.Until(AssistantState.WaitingForWakeWord));
        var speechToText = new ScriptedSpeechToText("Jarvis, ¿qué hora es?");
        List<bool> duckedWhileTelling = [];
        activity.ProblemReported += (_, _) => duckedWhileTelling.Add(ducker.IsDucked);

        await RunAsync(microphone, speechToText, new FailingConversation(new InvalidOperationException("boom")), failing: true);

        Assert.Equal([true], duckedWhileTelling);
        Assert.False(ducker.IsDucked);
    }

    private List<string> RecordProblems()
    {
        List<string> problems = [];
        activity.ProblemReported += (_, message) => problems.Add(message);
        return problems;
    }

    private List<ConversationTone> RecordTones()
    {
        List<ConversationTone> tones = [];
        activity.ToneChanged += (_, tone) => tones.Add(tone);
        return tones;
    }

    private ScriptedMicrophone Microphone(params MicrophoneStep[] steps) => new(activity, steps);

    private async Task<List<AssistantState>> RunAsync(
        ScriptedMicrophone microphone,
        ScriptedSpeechToText speechToText,
        IConversationEngine engine,
        ISpeakerVerifier? speakers = null,
        RecordingSpeaker? speaker = null,
        TimeSpan? listenTimeout = null,
        TimeSpan? followUpWindow = null,
        bool failing = false)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        microphone.Exhausted = cts.Cancel;

        var options = Options.Create(new PipelineOptions
        {
            WakeWords = ["Jarvis"],
            WakeAcknowledgement = Acknowledgement,
            FailureMessage = FailureMessage,
            ErrorBackoff = TimeSpan.Zero,
            ListenTimeout = listenTimeout ?? TimeSpan.FromSeconds(8),
            FollowUpWindow = followUpWindow ?? TimeSpan.Zero,
            BargeInMinSpeech = TimeSpan.Zero,
        });
        var hearing = new Hearing(
            microphone,
            new TaggedVoiceActivityDetector(),
            speechToText,
            speakers ?? new TaggedSpeakers(enrolled: false),
            options,
            activity,
            time,
            hearingLog);
        var pipeline = new VoicePipeline(
            hearing,
            engine,
            textToSpeech,
            speaker ?? new RecordingSpeaker(),
            ducker,
            activity,
            options,
            time,
            pipelineLog);

        List<AssistantState> states = [];
        activity.StateChanged += (_, state) => states.Add(state);

        await pipeline.RunAsync(cts.Token);
        Assert.Empty(hearingLog.Errors);
        if (failing)
            Assert.StartsWith("Assistant turn failed", Assert.Single(pipelineLog.Errors));
        else
            Assert.Empty(pipelineLog.Errors);

        return states;
    }
}
