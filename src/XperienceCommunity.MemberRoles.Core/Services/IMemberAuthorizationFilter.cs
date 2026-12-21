namespace XperienceCommunity.MemberRoles.Services
{
    [Obsolete("Migrate to using built in Xperience Member Roles and the .HasAccess(ClaimsPrinciple user), unless object isn't a Content Item.", DiagnosticId = "MRMigration-001")]
    public interface IMemberAuthorizationFilter
    {
        /// <summary>
        /// Only types that inherit IPermissionConfigurationBase (or the derived interfaces IMemberPermissionConfiguration / the Reusable Schema IXperienceCommunityMemberPermissionConfiguration) will be checked, the rest will be returned.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="items"></param>
        /// <returns></returns>
        Task<IEnumerable<T>> RemoveUnauthorizedItems<T>(IEnumerable<T> items);

        /// <summary>
        /// Only types that inherit IPermissionConfigurationBase (or the derived interfaces IMemberPermissionConfiguration / the Reusable Schema IXperienceCommunityMemberPermissionConfiguration) will be checked, the rest will be returned.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="items"></param>
        /// <returns></returns>
        Task<IEnumerable<T>> RemoveUnauthorizedItems<T>(IEnumerable<T> items, bool userIsAuthenticated, string[] userRoles);
    }
}
