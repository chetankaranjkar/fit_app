using GymManagement.Core.Privacy;
using Xunit;

namespace GymManagement.Core.Tests;

public sealed class MemberSensitiveAccessRulesTests
{
    [Fact]
    public void Member_can_access_their_own_records()
    {
        Assert.True(MemberSensitiveAccessRules.CanAccess(
            isSelf: true,
            hasUsersAccess: false,
            isAdmin: false,
            hasActiveCoachAssignment: false,
            memberInCallerScope: false));
    }

    [Fact]
    public void Assigned_trainer_can_access_the_member()
    {
        Assert.True(MemberSensitiveAccessRules.CanAccess(
            isSelf: false,
            hasUsersAccess: false,
            isAdmin: false,
            hasActiveCoachAssignment: true,
            memberInCallerScope: false));
    }

    [Fact]
    public void Unrelated_trainer_cannot_access_by_changing_the_member_id()
    {
        Assert.False(MemberSensitiveAccessRules.CanAccess(
            isSelf: false,
            hasUsersAccess: false,
            isAdmin: false,
            hasActiveCoachAssignment: false,
            memberInCallerScope: true));
    }

    [Fact]
    public void Staff_with_users_access_need_organization_and_branch_scope()
    {
        Assert.True(MemberSensitiveAccessRules.CanAccess(false, true, false, false, true));
        Assert.False(MemberSensitiveAccessRules.CanAccess(false, true, false, false, false));
    }

    [Fact]
    public void Administrator_outside_permitted_branches_is_denied()
    {
        Assert.False(MemberSensitiveAccessRules.CanAccess(false, false, true, false, false));
        Assert.True(MemberSensitiveAccessRules.CanAccess(false, false, true, false, true));
    }
}
