namespace Shared.Application.Auth;

public interface ISessionInfo
{
    bool IsAuthenticated { get; }
    IEnumerable<string> Roles { get; }
    int UserId { get; }
    int? TenantId { get; }
    string IdentityProviderSubject { get; }
    string GivenName { get; }
    string FamilyName { get; }
    string UserName { get; }
    string Email { get; }
    bool EmailVerified { get; }
    string Issuer { get; }
    Guid CorrelationId { get; }
    bool IsInRole(string role);
    IReadOnlyDictionary<string, string> Meta { get; }
}
