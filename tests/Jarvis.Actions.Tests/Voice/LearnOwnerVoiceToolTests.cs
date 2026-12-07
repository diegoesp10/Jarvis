using Jarvis.Actions.Tests.Fakes;
using Jarvis.Actions.Voice;
using Jarvis.Core.Speech;

namespace Jarvis.Actions.Tests.Voice;

public sealed class LearnOwnerVoiceToolTests
{
    private static readonly int PhraseCount = LearnOwnerVoiceTool.Phrases.Count;

    [Fact]
    public async Task Asks_for_every_phrase_and_learns_the_voice_from_scratch()
    {
        var speakers = new RecordingSpeakers();
        var voice = new ScriptedVoice([.. Enumerable.Repeat(true, PhraseCount)]);

        var result = await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), "{}", voice: voice);

        Assert.Equal(PhraseCount, voice.Prompts.Count);
        Assert.All(voice.Prompts.Zip(LearnOwnerVoiceTool.Phrases), pair => Assert.EndsWith(pair.Second, pair.First));
        Assert.StartsWith("Vamos a aprender tu voz", voice.Prompts[0]);
        Assert.Equal(PhraseCount, speakers.Enrolled?.Count);
        Assert.Equal(EnrollmentMode.Replace, speakers.Mode);
        Assert.StartsWith("Learned", result);
    }

    [Fact]
    public async Task Asks_again_for_a_phrase_that_was_too_quiet()
    {
        var speakers = new RecordingSpeakers();
        var voice = ScriptedVoice.Saying([TestClips.Quiet(), .. Enumerable.Range(0, PhraseCount).Select(_ => TestClips.Speech())]);

        await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), "{}", voice: voice);

        Assert.Equal(PhraseCount + 1, voice.Prompts.Count);
        Assert.StartsWith("Te he oído muy bajo", voice.Prompts[1]);
        Assert.EndsWith(LearnOwnerVoiceTool.Phrases[0], voice.Prompts[1]);
        Assert.Equal(PhraseCount, speakers.Enrolled?.Count);
    }

    [Fact]
    public async Task Moves_on_after_two_failed_attempts_at_a_phrase()
    {
        var speakers = new RecordingSpeakers();
        var voice = ScriptedVoice.Saying([null, TestClips.Speech(seconds: 0.5), .. Enumerable.Range(1, PhraseCount - 1).Select(_ => TestClips.Speech())]);

        await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), "{}", voice: voice);

        Assert.StartsWith("No te he oído", voice.Prompts[1]);
        Assert.Equal(PhraseCount + 1, voice.Prompts.Count);
        Assert.Equal(PhraseCount - 1, speakers.Enrolled?.Count);
    }

    [Fact]
    public async Task Does_not_learn_from_too_few_phrases()
    {
        var speakers = new RecordingSpeakers();

        var result = await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), "{}", voice: new ScriptedVoice(true, true));

        Assert.False(speakers.IsEnrolled);
        Assert.Contains("not learned", result);
    }

    [Fact]
    public async Task Adds_to_the_voice_already_learned_when_asked()
    {
        var speakers = new RecordingSpeakers(enrolled: true);
        var voice = new ScriptedVoice([.. Enumerable.Repeat(true, PhraseCount)]);

        var result = await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), """{"addToExisting":true}""", voice: voice);

        Assert.Equal(EnrollmentMode.Extend, speakers.Mode);
        Assert.StartsWith("Added", result);
    }

    [Fact]
    public async Task Learns_from_scratch_when_there_is_nothing_to_add_to()
    {
        var speakers = new RecordingSpeakers();
        var voice = new ScriptedVoice([.. Enumerable.Repeat(true, PhraseCount)]);

        await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), """{"addToExisting":true}""", voice: voice);

        Assert.Equal(EnrollmentMode.Replace, speakers.Mode);
    }

    [Fact]
    public async Task Does_not_ask_anything_without_the_speaker_model()
    {
        var voice = new ScriptedVoice(true, true, true, true, true);

        var result = await ToolRunner.RunAsync(new LearnOwnerVoiceTool(new RecordingSpeakers(available: false)), "{}", voice: voice);

        Assert.Empty(voice.Prompts);
        Assert.StartsWith("Error", result);
    }

    [Fact]
    public async Task Reports_why_the_voice_could_not_be_learned()
    {
        var speakers = new RecordingSpeakers(enrollmentError: "The phrases were too short.");
        var voice = new ScriptedVoice([.. Enumerable.Repeat(true, PhraseCount)]);

        var result = await ToolRunner.RunAsync(new LearnOwnerVoiceTool(speakers), "{}", voice: voice);

        Assert.Contains("The phrases were too short.", result);
    }
}
