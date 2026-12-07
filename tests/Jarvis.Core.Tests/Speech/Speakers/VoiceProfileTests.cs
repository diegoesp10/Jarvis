using Jarvis.Core.Speech.Speakers;

namespace Jarvis.Core.Tests.Speech.Speakers;

public sealed class VoiceProfileTests
{
    private static readonly VoiceProfilePolicy Policy = new(Threshold: 0.5f, MinThreshold: 0.35f, AdaptMargin: 0.1f, MaxEnrolled: 40, MaxAdapted: 3);
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 12, 0, 0, TimeSpan.FromHours(1));

    private readonly VoiceSpace space = new(seed: 7);

    [Fact]
    public void Learns_a_voice_and_tells_it_apart_from_a_stranger()
    {
        var owner = space.Voice();
        var profile = VoiceProfile.Enroll(space.Samples(owner, 6), Policy, Now).Profile;

        Assert.True(profile.Accepts(profile.Score(space.Sample(owner))));
        Assert.False(profile.Accepts(profile.Score(space.Sample(space.Voice()))));
    }

    [Fact]
    public void Discards_a_phrase_that_sounds_like_someone_else()
    {
        var owner = space.Voice();
        var samples = space.Samples(owner, 5);
        samples.Insert(2, space.Sample(space.Voice()));

        var enrollment = VoiceProfile.Enroll(samples, Policy, Now);

        Assert.Equal(5, enrollment.Accepted);
        Assert.Equal(1, enrollment.Rejected);
        Assert.Equal(5, enrollment.Profile.Templates.Count);
    }

    [Fact]
    public void Refuses_to_learn_from_too_few_phrases_of_the_same_voice()
    {
        var owner = space.Voice();
        List<float[]> samples = [.. space.Samples(owner, 2), space.Sample(space.Voice()), space.Sample(space.Voice())];

        Assert.Throws<InvalidOperationException>(() => VoiceProfile.Enroll(samples, Policy, Now));
        Assert.Throws<InvalidOperationException>(() => VoiceProfile.Enroll(space.Samples(owner, 2), Policy, Now));
    }

    [Fact]
    public void Keeps_the_configured_threshold_for_a_steady_voice()
    {
        var profile = VoiceProfile.Enroll(space.Samples(space.Voice(), 8, noise: 0.3f), Policy, Now).Profile;

        Assert.Equal(Policy.Threshold, profile.Threshold);
    }

    [Fact]
    public void Lowers_its_threshold_for_a_voice_that_varies_but_never_below_the_minimum()
    {
        var profile = VoiceProfile.Enroll(space.Samples(space.Voice(), 8, noise: 1.2f), Policy, Now).Profile;

        Assert.InRange(profile.Threshold, Policy.MinThreshold, Policy.Threshold - 0.01f);
    }

    [Fact]
    public void Adds_new_phrases_that_sound_like_the_owner()
    {
        var owner = space.Voice();
        var profile = VoiceProfile.Enroll(space.Samples(owner, 4), Policy, Now).Profile;
        List<float[]> more = [.. space.Samples(owner, 2), space.Sample(space.Voice())];

        var extended = profile.Extend(more, Policy, Now.AddDays(1));

        Assert.Equal(2, extended.Accepted);
        Assert.Equal(1, extended.Rejected);
        Assert.Equal(6, extended.Profile.Templates.Count);
        Assert.All(extended.Profile.Templates, template => Assert.Equal(VoiceSampleSource.Enrolled, template.Source));
    }

    [Fact]
    public void Adds_nothing_when_every_new_phrase_is_someone_else()
    {
        var profile = VoiceProfile.Enroll(space.Samples(space.Voice(), 4), Policy, Now).Profile;

        Assert.Throws<InvalidOperationException>(() => profile.Extend([space.Sample(space.Voice())], Policy, Now));
    }

    [Fact]
    public void Adapts_to_confident_matches_and_keeps_only_the_latest_ones()
    {
        var owner = space.Voice();
        var profile = VoiceProfile.Enroll(space.Samples(owner, 4), Policy, Now).Profile;
        var heard = space.Samples(owner, 4);

        foreach (var (sample, minute) in heard.Select((sample, index) => (sample, index)))
            profile = profile.Adapt(sample, profile.Score(sample), Policy, Now.AddMinutes(minute)) ?? profile;

        var adapted = profile.Templates.Where(template => template.Source == VoiceSampleSource.Adapted).ToList();
        Assert.Equal(heard.Skip(1), adapted.Select(template => template.Embedding));
        Assert.Equal(4 + Policy.MaxAdapted, profile.Templates.Count);
    }

    [Fact]
    public void Does_not_adapt_to_a_doubtful_or_repeated_match()
    {
        var owner = space.Voice();
        var samples = space.Samples(owner, 4);
        var profile = VoiceProfile.Enroll(samples, Policy, Now).Profile;

        Assert.Null(profile.Adapt(space.Sample(owner), profile.Threshold + (Policy.AdaptMargin / 2), Policy, Now));
        Assert.Null(profile.Adapt(samples[0], 1f, Policy, Now));
    }

    [Fact]
    public void Restores_a_saved_profile()
    {
        var template = new VoiceTemplate(space.Voice(), VoiceSampleSource.Enrolled, Now);

        var profile = VoiceProfile.Restore([template], 0.42f);

        Assert.Equal(0.42f, profile.Threshold);
        Assert.Equal([template], profile.Templates);
        Assert.Throws<ArgumentException>(() => VoiceProfile.Restore([], 0.5f));
    }
}
