namespace GymManagement.Core.Privacy;

/// <summary>
/// Object-level access for progress photos and body measurements.
/// A trainer role alone is not enough. Users directory access still requires
/// organization and branch scope. An active coach assignment grants the assigned trainer.
/// </summary>
public static class MemberSensitiveAccessRules
{
    public static bool CanAccess(
        bool isSelf,
        bool hasUsersAccess,
        bool isAdmin,
        bool hasActiveCoachAssignment,
        bool memberInCallerScope)
    {
        if (isSelf)
            return true;
        if (hasActiveCoachAssignment)
            return true;
        if ((isAdmin || hasUsersAccess) && memberInCallerScope)
            return true;
        return false;
    }
}
