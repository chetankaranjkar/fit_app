namespace GymManagement.Core.Privacy;

public static class ProgressPhotoAngleRules
{
    public const string Front = "Front";
    public const string LeftSide = "LeftSide";
    public const string RightSide = "RightSide";
    public const string Back = "Back";
    public const string LegacySide = "Side";
    public const string FullBody = "FullBody";

    public static readonly string[] CanonicalAngles = [Front, LeftSide, RightSide, Back];

    public static string Normalize(string? imageType)
    {
        var value = (imageType ?? string.Empty).Trim();
        if (value.Equals(Front, StringComparison.OrdinalIgnoreCase)) return Front;
        if (value.Equals(LeftSide, StringComparison.OrdinalIgnoreCase) || value.Equals("Left", StringComparison.OrdinalIgnoreCase))
            return LeftSide;
        if (value.Equals(RightSide, StringComparison.OrdinalIgnoreCase) || value.Equals("Right", StringComparison.OrdinalIgnoreCase))
            return RightSide;
        if (value.Equals(Back, StringComparison.OrdinalIgnoreCase)) return Back;
        if (value.Equals(LegacySide, StringComparison.OrdinalIgnoreCase)) return LegacySide;
        if (value.Equals(FullBody, StringComparison.OrdinalIgnoreCase)) return FullBody;
        return string.IsNullOrWhiteSpace(value) ? Front : value;
    }

    public static bool SameAngle(string? left, string? right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    public static string DisplayName(string? imageType) => Normalize(imageType) switch
    {
        Front => "Front",
        LeftSide => "Left side",
        RightSide => "Right side",
        Back => "Back",
        LegacySide => "Side",
        FullBody => "Full body",
        var other => other,
    };
}
