namespace XperienceCommunity.MemberRoles.Interfaces
{
    /// <summary>
    /// Only used as a unifying Interface, your model should inherit either
    /// IXperienceCommunityMemberPermissionConfiguration or IMemberPermissionConfiguration in order to filter
    /// </summary>
    [Obsolete("Migrate to using built in Xperience Member Roles and the IContentItemFieldsSource.HasAccess(ClaimsPrinciple user), unless object isn't a Content Item.", DiagnosticId = "MRMigration-001")]
    public interface IPermissionConfigurationBase
    {
    }
}
