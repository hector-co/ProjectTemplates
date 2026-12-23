namespace Shared.Application.Identity;

public interface IIdentityProviderProvisioningService
{
    Task<string> CreateUserAsync(
        string email,
        string firstName,
        string lastName,
        IEnumerable<string> roles,
        IDictionary<string, string> attributes,
        CancellationToken ct = default);

    Task<string> FindOrCreateInviteeAsync(
        string email,
        string firstName,
        string lastName,
        CancellationToken ct = default);

    Task SendActivationEmailAsync(
        string identityProviderUserId,
        string redirectUri,
        CancellationToken ct = default);
}
