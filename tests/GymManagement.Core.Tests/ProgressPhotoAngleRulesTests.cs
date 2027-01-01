using GymManagement.Core.Privacy;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class ProgressPhotoAngleRulesTests
{
    [Theory]
    [InlineData("Front", "Front")]
    [InlineData("left", "LeftSide")]
    [InlineData("RightSide", "RightSide")]
    [InlineData("Back", "Back")]
    [InlineData("Side", "Side")]
    [InlineData("", "Front")]
    public void Canonical_angles_are_normalized(string input, string expected)
    {
        Assert.Equal(expected, ProgressPhotoAngleRules.Normalize(input));
    }

    [Fact]
    public void Legacy_side_does_not_match_left_or_right()
    {
        Assert.False(ProgressPhotoAngleRules.SameAngle("Side", "LeftSide"));
        Assert.False(ProgressPhotoAngleRules.SameAngle("Side", "RightSide"));
        Assert.True(ProgressPhotoAngleRules.SameAngle("Side", "side"));
        Assert.Equal("Left side", ProgressPhotoAngleRules.DisplayName("Left"));
    }
}
