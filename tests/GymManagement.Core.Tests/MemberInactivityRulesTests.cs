using GymManagement.Core.Attendance;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class MemberInactivityRulesTests
{
    private static readonly DateTime AsOf = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);

    private static MemberInactivityFacts Facts(
        DateTime registered,
        DateTime? lastVisit,
        bool frozen,
        int threshold) => new()
    {
        RegisteredAtUtc = registered,
        LastAttendanceUtc = lastVisit,
        MembershipFrozen = frozen,
        ThresholdDays = threshold,
        AsOfUtc = AsOf,
        UtcOffsetMinutes = 0,
    };

    [Fact]
    public void Visit_older_than_the_threshold_is_confirmed_inactivity()
    {
        var result = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), AsOf.AddDays(-10), false, 7));

        Assert.True(result.Include);
        Assert.Equal(MemberInactivityKind.ConfirmedInactive, result.Kind);
        Assert.Equal(10, result.DaysSinceLastAttendance);
        Assert.Equal("ConfirmedInactive:2026-11-20:7", result.EpisodeKey);
    }

    [Fact]
    public void Recent_visit_is_not_listed()
    {
        var result = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), AsOf.AddDays(-3), false, 7));

        Assert.False(result.Include);
    }

    [Fact]
    public void Established_member_with_no_visits_is_not_called_inactive()
    {
        var result = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), null, false, 14));

        Assert.Equal(MemberInactivityKind.NoRecordedAttendance, result.Kind);
        Assert.Null(result.DaysSinceLastAttendance);
        Assert.Equal("No recorded attendance", result.StatusLabel);
        Assert.DoesNotContain("ConfirmedInactive", result.EpisodeKey);
    }

    [Fact]
    public void New_member_with_no_visits_is_separate_from_missing_attendance()
    {
        var result = MemberInactivityRules.Classify(Facts(AsOf.AddDays(-2), null, false, 7));

        Assert.Equal(MemberInactivityKind.NewMember, result.Kind);
        Assert.Contains("joined 2 days ago", result.StatusLabel);
    }

    [Fact]
    public void Frozen_membership_is_not_confirmed_inactivity()
    {
        var result = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), AsOf.AddDays(-40), true, 30));

        Assert.Equal(MemberInactivityKind.FrozenMembership, result.Kind);
        Assert.Equal("Frozen membership", result.StatusLabel);
        Assert.Equal(40, result.DaysSinceLastAttendance);
    }

    [Fact]
    public void Same_episode_and_note_matches_and_a_new_visit_changes_the_key()
    {
        Assert.True(MemberInactivityRules.SameFollowUp("Contacted", " Called ", "Contacted", "Called"));
        var first = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), AsOf.AddDays(-20), false, 14));
        var afterVisit = MemberInactivityRules.Classify(Facts(new DateTime(2026, 1, 1), AsOf.AddDays(-16), false, 14));
        Assert.NotEqual(first.EpisodeKey, afterVisit.EpisodeKey);
        Assert.Equal(MemberInactivityRules.InvalidThresholdMessage, MemberInactivityRules.ValidateThreshold(10));
    }
}
