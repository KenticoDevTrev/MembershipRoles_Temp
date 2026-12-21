using XperienceCommunity.MemberRoles.Models;

namespace XperienceCommunity.MemberRoles.Repositories
{
    [Obsolete("Migrate to using built in Xperience Member Roles and the IContentItemFieldsSource.HasAccess(ClaimsPrinciple user), unless object isn't a Content Item.", DiagnosticId = "MRMigration-001")]
    public interface IMemberAuthenticationContext
    {
        /// <summary>
        /// Gets the current Authenticated User and roles.
        /// </summary>
        /// <returns>The basic Authenticated information for the current user.</returns>
        public Task<AuthenticationContext> GetAuthenticationContext();
    }
}
