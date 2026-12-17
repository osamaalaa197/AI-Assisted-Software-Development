using GeoAssets.Api.Features.Users.Rules;
using GeoAssets.Api.Shared.Domain;

namespace GeoAssets.Tests.Unit.Users;

/// <summary>
/// T-07 part 1 — the user rules without a database: input of api-contract §Input validation with the T-07 decisions
/// (Q4), R-05 self rules (TC-016) and the last-admin rule (TC-017), username format (TC-077 part).
/// </summary>
public class UserRulesTests
{
    private static Dictionary<string, string> Create(string? fullName = "Noura", string? username = "noura",
        string? role = UserRoles.Viewer, string? password = "12345678") =>
        UserInput.ValidateCreate(fullName, username, role, password).Errors;

    [Fact]
    public void TC011_ValidInput_HasNoErrors_AndFullNameIsTrimmed()
    {
        var result = UserInput.ValidateCreate("  نورة القحطاني ", "noura", UserRoles.Admin, "12345678");

        Assert.Empty(result.Errors);
        Assert.Equal("نورة القحطاني", result.FullName);
    }

    [Fact]
    public void TC011_PasswordOf7Characters_IsInvalidValue_8And128AreValid_129IsInvalid()
    {
        Assert.Equal("INVALID_VALUE", Create(password: "1234567")["password"]);
        Assert.Empty(Create(password: new string('x', 8)));
        Assert.Empty(Create(password: new string('x', 128)));
        Assert.Equal("INVALID_VALUE", Create(password: new string('x', 129))["password"]);
        Assert.Equal("INVALID_VALUE", Create(password: null)["password"]); // Q4: the table lists only INVALID_VALUE
    }

    [Fact]
    public void TC011_MissingFields_AreRequired_EachUnderItsOwnField()
    {
        var errors = Create(fullName: "   ", username: "", role: null);

        Assert.Equal("REQUIRED", errors["fullName"]);
        Assert.Equal("REQUIRED", errors["username"]);
        Assert.Equal("REQUIRED", errors["role"]);
    }

    [Fact]
    public void TC011_FullNameOver100_IsMaxLength_ControlCharacter_IsInvalidValue_UnknownRole_IsInvalidValue()
    {
        Assert.Empty(Create(fullName: new string('ن', 100)));
        Assert.Equal("MAX_LENGTH", Create(fullName: new string('ن', 101))["fullName"]);
        Assert.Equal("INVALID_VALUE", Create(fullName: "Nou\u0007ra")["fullName"]);
        Assert.Equal("INVALID_VALUE", Create(role: "OWNER")["role"]);
        Assert.Equal("INVALID_VALUE", Create(role: "admin")["role"]); // enum values are upper case (api-contract)
    }

    [Theory]
    [InlineData("has space")]
    [InlineData(" lead")]
    [InlineData("bidi\u202Eevil")]
    [InlineData("bidi\u2067iso")]
    [InlineData("ctl\u0001x")]
    [InlineData("ab")]
    [InlineData("semi;colon")]
    [InlineData("at@sign")]
    public void TC077_UsernameWithSpacesBidiControlOrBadLength_IsInvalidValue(string username) =>
        Assert.Equal("INVALID_VALUE", Create(username: username)["username"]);

    [Fact]
    public void TC077_Username51Characters_IsInvalidValue_50IsValid()
    {
        Assert.Empty(Create(username: new string('a', 50)));
        Assert.Equal("INVALID_VALUE", Create(username: new string('a', 51))["username"]);
    }

    [Theory]
    [InlineData("نورة")]
    [InlineData("sara.d")]
    [InlineData("a_b-c.9")]
    [InlineData("Omar")]
    public void TC077_UsernameWithLettersOfAnyLanguageDigitsDotUnderscoreDash_IsValid(string username) =>
        Assert.Empty(Create(username: username));

    [Fact]
    public void TC016_SelfRoleChange_IsRefused_SameRoleIsAllowed()
    {
        Assert.Equal("SELF_ROLE_CHANGE", AdminRules.CheckUpdate(actorId: 5, targetId: 5, currentRole: UserRoles.Admin,
            newRole: UserRoles.Viewer, isActive: true, otherActiveAdmins: 3));
        Assert.Null(AdminRules.CheckUpdate(5, 5, UserRoles.Admin, UserRoles.Admin, true, 0));
    }

    [Fact]
    public void TC016_SelfDeactivate_IsRefused()
    {
        Assert.Equal("SELF_DEACTIVATE", AdminRules.CheckDeactivate(actorId: 5, targetId: 5, targetRole: UserRoles.Admin,
            isActive: true, otherActiveAdmins: 3));
    }

    [Fact]
    public void TC017_DeactivatingOrDemotingTheLastActiveAdmin_IsRefused()
    {
        Assert.Equal("LAST_ACTIVE_ADMIN", AdminRules.CheckDeactivate(1, 2, UserRoles.Admin, true, otherActiveAdmins: 0));
        Assert.Equal("LAST_ACTIVE_ADMIN", AdminRules.CheckUpdate(1, 2, UserRoles.Admin, UserRoles.Viewer, true, otherActiveAdmins: 0));
    }

    [Fact]
    public void TC017_WhenAnotherActiveAdminRemains_OrTheTargetIsNoActiveAdmin_TheChangeIsAllowed()
    {
        Assert.Null(AdminRules.CheckDeactivate(1, 2, UserRoles.Admin, true, otherActiveAdmins: 1));
        Assert.Null(AdminRules.CheckDeactivate(1, 2, UserRoles.Viewer, true, otherActiveAdmins: 0));
        Assert.Null(AdminRules.CheckDeactivate(1, 2, UserRoles.Admin, isActive: false, otherActiveAdmins: 0)); // no-op (Q6)
        Assert.Null(AdminRules.CheckUpdate(1, 2, UserRoles.Admin, UserRoles.Viewer, isActive: false, otherActiveAdmins: 0));
        Assert.Null(AdminRules.CheckUpdate(1, 2, UserRoles.Viewer, UserRoles.Admin, true, otherActiveAdmins: 0));
    }

    [Fact]
    public void TC015_ChangesThatRevokeSessions_AreRoleChangeAndActiveStateChangeOnly()
    {
        Assert.True(AdminRules.UpdateRevokesSessions(UserRoles.Admin, UserRoles.Viewer));
        Assert.False(AdminRules.UpdateRevokesSessions(UserRoles.Viewer, UserRoles.Viewer)); // name/username only (Q6)
    }
}
