namespace Shared.Application.Auth;

public static class SessionInfoExtensions
{
    public static bool IsAdmin(this ISessionInfo sessionInfo)
    {
        return sessionInfo.IsInRole(AuthConstants.Roles.Admin);
    }

    public static bool IsUser(this ISessionInfo sessionInfo)
    {
        return sessionInfo.IsInRole(AuthConstants.Roles.User);
    }

    public static int GetUserId(this ISessionInfo sessionInfo)
    {
        if (!sessionInfo.IsUser())
            return default;

        return sessionInfo.Meta.TryGetValue("UserId", out var value)
            && int.TryParse(value, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var id)
            && id > 0 ? id : default;
    }

    public static bool IsTenantAdmin(this ISessionInfo sessionInfo) =>
        sessionInfo.IsAuthenticated && sessionInfo.IsInRole(AuthConstants.Roles.TenantAdmin);

    public static int? GetTenantId(this ISessionInfo sessionInfo) =>
        sessionInfo.IsTenantAdmin() ? sessionInfo.TenantId : null;

    public static int? GetTenantScopeId(this ISessionInfo sessionInfo) =>
        sessionInfo.IsAuthenticated && (sessionInfo.IsTenantAdmin() || sessionInfo.IsInRole(AuthConstants.Roles.TenantMember))
            ? sessionInfo.TenantId
            : null;
}
