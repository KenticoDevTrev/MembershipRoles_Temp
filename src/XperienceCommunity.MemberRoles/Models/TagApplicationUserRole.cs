using CMS.ContentEngine;
using Microsoft.AspNetCore.Identity;

namespace XperienceCommunity.MemberRoles.Models
{
    [Obsolete("Migrate to using built in Xperience Member Roles and the IContentItemFieldsSource.HasAccess(ClaimsPrinciple user), unless object isn't a Content Item.", DiagnosticId = "MRMigration-001")]
    public class TagApplicationUserRole : IdentityRole<int>
    {
        public virtual void SetRoleFromTag<TRole>(TagInfo tag) where TRole : TagApplicationUserRole, new()
        {
            Id = tag.TagID;
            Name = tag.TagName;
            NormalizedName = tag.TagName.Normalize();
            ConcurrencyStamp = tag.TagLastModified.ToString();
        }
    }
}
