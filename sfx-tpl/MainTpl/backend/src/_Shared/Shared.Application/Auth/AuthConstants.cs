namespace Shared.Application.Auth;

public static class AuthConstants
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string User = "User";
        public const string TenantAdmin = "TenantAdmin";
        public const string TenantMember = "TenantMember";
    }

    public static class Claims
    {
        public const string CustomClaimPrefix = "custom:";
        public const string TenantId = "tenant_id";
        public const string CustomTenantId = CustomClaimPrefix + "tenantId";

        public const string Role = "role";
        public const string Subject = "sub";
        public const string Name = "name";
        public const string PreferredUsername = "preferred_username";
        public const string GivenName = "given_name";
        public const string FamilyName = "family_name";
        public const string SurName = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/surname";
        public const string Email = "email";
        public const string EmailVerified = "email_verified";
        public const string Issuer = "iss";
        public const string Audience = "aud";
    }
}
