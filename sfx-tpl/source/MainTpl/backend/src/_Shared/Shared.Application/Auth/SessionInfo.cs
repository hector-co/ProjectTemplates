using Microsoft.AspNetCore.Http;
using System.Globalization;
using System.Security.Claims;

namespace Shared.Application.Auth;

public class SessionInfo : ISessionInfo
{
    private IEnumerable<string> _roles = [];
    private readonly Dictionary<string, string> _meta = new(StringComparer.OrdinalIgnoreCase);

    public int UserId { get; private set; } = 0;
    public int? TenantId { get; private set; }
    public string IdentityProviderSubject { get; private set; } = string.Empty;
    public IEnumerable<string> Roles => [.. _roles];
    public bool IsAuthenticated { get; private set; }

    public string GivenName { get; private set; } = string.Empty;

    public string FamilyName { get; private set; } = string.Empty;

    public string UserName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;
    public bool EmailVerified { get; private set; }
    public string Issuer { get; private set; } = string.Empty;

    public Guid CorrelationId { get; private set; } = Guid.NewGuid();

    public IReadOnlyDictionary<string, string> Meta => _meta.AsReadOnly();

    public bool IsInRole(string role)
    {
        return _roles.Contains(role);
    }

    internal Task SetData(HttpContext context)
    {
        var identity = context.User.Identity as ClaimsIdentity;
        IsAuthenticated = identity?.IsAuthenticated is true;
        var claims = IsAuthenticated ? identity!.Claims.ToArray() : [];

        _roles = GetClaimValues(claims, identity?.RoleClaimType ?? ClaimTypes.Role)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        UserName = GetClaimValues(claims, AuthConstants.Claims.PreferredUsername, AuthConstants.Claims.Name, ClaimTypes.Name).FirstOrDefault() ?? "";
        GivenName = GetClaimValues(claims, AuthConstants.Claims.GivenName, ClaimTypes.GivenName).FirstOrDefault() ?? "";
        FamilyName = GetClaimValues(claims, AuthConstants.Claims.FamilyName, AuthConstants.Claims.SurName).FirstOrDefault() ?? "";
        Email = GetClaimValues(claims, AuthConstants.Claims.Email, ClaimTypes.Email).FirstOrDefault() ?? "";
        EmailVerified = bool.TryParse(
            GetClaimValues(claims, AuthConstants.Claims.EmailVerified).FirstOrDefault(),
            out var emailVerified) && emailVerified;
        var subValue = GetClaimValues(claims, AuthConstants.Claims.Subject, ClaimTypes.NameIdentifier).FirstOrDefault() ?? "";
        UserId = int.TryParse(subValue, NumberStyles.None, CultureInfo.InvariantCulture, out var userId) ? userId : 0;
        IdentityProviderSubject = subValue;
        Issuer = GetClaimValues(claims, AuthConstants.Claims.Issuer).FirstOrDefault() ?? "";

        var tenantClaims = GetClaimValues(claims, AuthConstants.Claims.TenantId, AuthConstants.Claims.CustomTenantId).Take(2).ToArray();
        TenantId = tenantClaims.Length == 1
            && int.TryParse(tenantClaims[0], NumberStyles.None, CultureInfo.InvariantCulture, out var tenantId)
            && tenantId > 0 ? tenantId : null;

        LoadCustomClaims(claims);
        return Task.CompletedTask;
    }

    private void LoadCustomClaims(IEnumerable<Claim> claims)
    {
        _meta.Clear();
        var prefix = AuthConstants.Claims.CustomClaimPrefix;
        var groups = claims
            .Where(claim => claim.Type.Length > prefix.Length
                && claim.Type.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && !claim.Type.Equals(AuthConstants.Claims.CustomTenantId, StringComparison.OrdinalIgnoreCase))
            .GroupBy(claim => claim.Type[prefix.Length..], _meta.Comparer);

        foreach (var group in groups)
        {
            var values = group.Select(claim => claim.Value).Distinct(StringComparer.Ordinal).Take(2).ToArray();
            if (values.Length == 1)
                _meta.Add(group.Key, values[0]);
        }
    }

    private static IEnumerable<string> GetClaimValues(IEnumerable<Claim> claims, params string[] claimTypes) =>
        claims.Where(claim => claimTypes.Contains(claim.Type, StringComparer.OrdinalIgnoreCase))
            .Select(claim => claim.Value);
}
