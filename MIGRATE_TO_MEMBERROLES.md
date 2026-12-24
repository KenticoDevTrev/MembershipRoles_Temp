# Migrate from XperienceCommunity.MemberRoles to Xperience's Built in Member Roles

Use the below scripts to migrate your data.  **ALWAYS BACK UP YOUR DATA BEFORE THIS** - Don't be 'that guy'

## Migrate Tag Roles into MemberRoles

This sets the MemberRoleID to be the same as the TagID, making all joining tables one-to-one.

**Be sure to update the first line to set the TagTaxonomyID to your Role Tags**

```sql
  -- SET THIS FIRST
  declare @RoleTagTaxonomyID int = 1;

  -- OPTIONAL - Clear existint tables
  delete from CMS_MemberRoleMember
  delete from CMS_MemberRole
  delete from CMS_ContentItemMemberRole

  -- Insert new values for MemberRoles, keeping same GUID in case you have any Role Content Item Selectors (although may need to update logic for those...)
  SET IDENTITY_INSERT dbo.CMS_MemberRole ON;
  insert into CMS_MemberRole ([MemberRoleID],[MemberRoleGUID],[MemberRoleName],[MemberRoleDisplayName],[MemberRoleDescription])
  select TagID as MemberRoleID, TagGuid as MemberRoleGuid, TagName as MemberRoleName, TagTitle as MemberRoleDisplayName, TagDescription as MemberRoleDescription
  from CMS_Tag where TagTaxonomyID = @RoleTagTaxonomyID order by TagID
  
  declare @NewSeed int = (select top 1 (TagID+1) from CMS_Tag where TagTaxonomyID = @RoleTagTaxonomyID order by TagID Desc)
  DBCC CHECKIDENT ('CMS_MemberRole', RESEED, @NewSeed);

  SET IDENTITY_INSERT dbo.CMS_MemberRole OFF;
```

## Migrate Member Roles

Below moves over your Member Roles, as well as recreates the performance indexes (optional)

``` sql
  -- Add Member Role Members
  insert into CMS_MemberRoleMember (MemberRoleMemberMemberID, MemberRoleMemberMemberRoleID)
  select distinct MemberRoleTagMemberID as MemberRoleMemberMemberID, MemberRoleTagTagID as MemberRoleMemberMemberRoleID from XperienceCommunity_MemberRoleTag
  
GO
DROP INDEX IF EXISTS [IC__MemberRoleMember_MemberIDToMemberRoleID] ON dbo.CMS_MemberRoleMember;

CREATE NONCLUSTERED INDEX [IC__MemberRoleMember_MemberIDToMemberRoleID] ON [dbo].CMS_MemberRoleMember
(
	MemberRoleMemberMemberID ASC,
	MemberRoleMemberMemberRoleID ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 95, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO

GO
DROP INDEX IF EXISTS [IC__MemberRoleMember_MemberRoleIDToMemberID] ON dbo.CMS_MemberRoleMember;

CREATE NONCLUSTERED INDEX [IC__MemberRoleMember_MemberRoleIDToMemberID] ON [dbo].CMS_MemberRoleMember
(
	MemberRoleMemberMemberRoleID ASC,
	MemberRoleMemberMemberID ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 95, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
GO

```

## Migrate Web Page Item Roles and Content Folder Roles

The below script takes each item, scans up to 9 levels (you can add additional levels if your content is deeper than 9 levels) and figures out it's proper Secure setting, as well as Roles, and updates the appropriate tables.

``` sql

-- set ContentItemIsSecured
update CI
set ContentItemIsSecured = AllItems.InheritedMemberPermissionRequiresAuthentication
from CMS_ContentItem CI 
inner join (
Select 
distinct 
InheritedMemberPermissionContentItemID,
InheritedMemberPermissionRequiresAuthentication,
InheritedMemberPermissionRoleTagID

from 
(
	select 
	ContentItemToSecuritySettings.ContentItemID as InheritedMemberPermissionContentItemID,
	ContentItemToSecuritySettings.RequiresAuthentication as InheritedMemberPermissionRequiresAuthentication,
	XperienceCommunity_WebPageItemRoleTag.WebPageItemRoleTagTagID as InheritedMemberPermissionRoleTagID
	 from (

		select WebPageItemContentItemID as ContentItemID, 
		case when WebPageItemMemberPermissionSettingBreakInheritance is null then null else WebPageItemMemberPermissionSettingWebPageItemID end as WebPageItemIDTaxonomyCheck,
		COALESCE(WebPageItemMemberPermissionSettingIsSecured, 0) as RequiresAuthentication

		from 
		(
			select WP1.WebPageItemContentItemID,
			COALESCE(null, 

			-- Add more if you need more levels
			MPS1.WebPageItemMemberPermissionSettingID, 
			MPS2.WebPageItemMemberPermissionSettingID, 
			MPS3.WebPageItemMemberPermissionSettingID, 
			MPS4.WebPageItemMemberPermissionSettingID, 
			MPS5.WebPageItemMemberPermissionSettingID,
			MPS6.WebPageItemMemberPermissionSettingID,
			MPS7.WebPageItemMemberPermissionSettingID,
			MPS8.WebPageItemMemberPermissionSettingID,
			MPS9.WebPageItemMemberPermissionSettingID
			
			) as MemberPermissionID
			from CMS_WebPageItem as WP1 left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS1 on WP1.WebPageItemID = MPS1.WebPageItemMemberPermissionSettingWebPageItemID and MPS1.WebPageItemMemberPermissionSettingBreakInheritance = 1
			
			-- Add more if you need more levels
			left join CMS_WebPageItem as WP2 on WP1.WebPageItemParentID = WP2.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS2 on WP2.WebPageItemID = MPS2.WebPageItemMemberPermissionSettingWebPageItemID and MPS2.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP3 on WP2.WebPageItemParentID = WP3.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS3 on WP3.WebPageItemID = MPS3.WebPageItemMemberPermissionSettingWebPageItemID and MPS3.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP4 on WP3.WebPageItemParentID = WP4.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS4 on WP4.WebPageItemID = MPS4.WebPageItemMemberPermissionSettingWebPageItemID and MPS4.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP5 on WP4.WebPageItemParentID = WP5.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS5 on WP5.WebPageItemID = MPS5.WebPageItemMemberPermissionSettingWebPageItemID and MPS5.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP6 on WP5.WebPageItemParentID = WP6.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS6 on WP6.WebPageItemID = MPS6.WebPageItemMemberPermissionSettingWebPageItemID and MPS6.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP7 on WP6.WebPageItemParentID = WP7.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS7 on WP7.WebPageItemID = MPS7.WebPageItemMemberPermissionSettingWebPageItemID and MPS7.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP8 on WP7.WebPageItemParentID = WP8.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS8 on WP8.WebPageItemID = MPS8.WebPageItemMemberPermissionSettingWebPageItemID and MPS8.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP9 on WP8.WebPageItemParentID = WP9.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS9 on WP9.WebPageItemID = MPS9.WebPageItemMemberPermissionSettingWebPageItemID and MPS9.WebPageItemMemberPermissionSettingBreakInheritance = 1

			where WP1.WebPageItemContentItemID in (select WPI.WebPageItemContentItemID from CMS_WebPageItem WPI )
		) WebPageToPermission
		left join XperienceCommunity_WebPageItemMemberPermissionSetting on WebPageToPermission.MemberPermissionID = WebPageItemMemberPermissionSettingID
	) ContentItemToSecuritySettings
	left join XperienceCommunity_WebPageItemRoleTag on WebPageItemIDTaxonomyCheck = WebPageItemRoleTagWebPageItemID

	UNION ALL

	select 
	ContentItemID as InheritedMemberPermissionContentItemID,
	ContentItemToSecuritySettings.RequiresAuthentication as InheritedMemberPermissionRequiresAuthentication,
	XperienceCommunity_ContentFolderRoleTag.ContentFolderRoleTagTagID as InheritedMemberPermissionRoleTagID
	 from (

		select ContentFolderID as ContentFolderID, 
		case when ContentFolderMemberPermissionSettingBreakInheritance is null then null else ContentFolderMemberPermissionContentFolderID end as ContentFolderIDTaxonomyCheck,
		COALESCE(ContentFolderMemberPermissionSettingBreakInheritance, 1) as BreakInheritance,
		COALESCE(ContentFolderMemberPermissionSettingIsSecured, 0) as RequiresAuthentication

		from 
		(
			Select CF1.ContentFolderID,
			COALESCE(null, 
			
			-- Add more if you need more levels
			CFS1.ContentFolderMemberPermissionSettingID,
			CFS2.ContentFolderMemberPermissionSettingID,
			CFS3.ContentFolderMemberPermissionSettingID,
			CFS4.ContentFolderMemberPermissionSettingID,
			CFS5.ContentFolderMemberPermissionSettingID,
			CFS6.ContentFolderMemberPermissionSettingID,
			CFS7.ContentFolderMemberPermissionSettingID,
			CFS8.ContentFolderMemberPermissionSettingID,
			CFS9.ContentFolderMemberPermissionSettingID

			) as MemberPermissionID
			from CMS_ContentItem
			inner join CMS_ContentFolder as CF1 on CF1.ContentFolderID = ContentItemContentFolderID	left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS1 on CF1.ContentFolderID = CFS1.ContentFolderMemberPermissionContentFolderID and CFS1.ContentFolderMemberPermissionSettingBreakInheritance = 1
	        
			-- Add more if you need more levels
			left join CMS_ContentFolder as CF2 on CF1.ContentFolderParentFolderID = CF2.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS2 on CF2.ContentFolderID = CFS2.ContentFolderMemberPermissionContentFolderID and CFS2.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF3 on CF2.ContentFolderParentFolderID = CF3.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS3 on CF3.ContentFolderID = CFS3.ContentFolderMemberPermissionContentFolderID and CFS3.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF4 on CF3.ContentFolderParentFolderID = CF4.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS4 on CF4.ContentFolderID = CFS4.ContentFolderMemberPermissionContentFolderID and CFS4.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF5 on CF4.ContentFolderParentFolderID = CF5.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS5 on CF5.ContentFolderID = CFS5.ContentFolderMemberPermissionContentFolderID and CFS5.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF6 on CF5.ContentFolderParentFolderID = CF6.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS6 on CF6.ContentFolderID = CFS6.ContentFolderMemberPermissionContentFolderID and CFS6.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF7 on CF6.ContentFolderParentFolderID = CF7.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS7 on CF7.ContentFolderID = CFS7.ContentFolderMemberPermissionContentFolderID and CFS7.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF8 on CF7.ContentFolderParentFolderID = CF8.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS8 on CF8.ContentFolderID = CFS8.ContentFolderMemberPermissionContentFolderID and CFS8.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF9 on CF8.ContentFolderParentFolderID = CF9.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS9 on CF9.ContentFolderID = CFS9.ContentFolderMemberPermissionContentFolderID and CFS9.ContentFolderMemberPermissionSettingBreakInheritance = 1

			where ContentItemID in (select CI.ContentItemID from CMS_ContentItem CI where CI.ContentItemID not in (Select WebPageItemContentItemId from CMS_WebPageItem))
		) ContentFolderToPermission
		left join XperienceCommunity_ContentFolderMemberPermissionSetting on ContentFolderToPermission.MemberPermissionID = ContentFolderMemberPermissionSettingID
	) ContentItemToSecuritySettings
	left join XperienceCommunity_ContentFolderRoleTag on ContentFolderIDTaxonomyCheck = ContentFolderRoleTagContentFolderID
	inner join CMS_ContentItem on ContentItemContentFolderID = ContentItemToSecuritySettings.ContentFolderID
) Combined
) AllItems on CI.ContentItemID = InheritedMemberPermissionContentItemID
where CI.ContentItemIsSecured <> AllItems.InheritedMemberPermissionRequiresAuthentication


-- set Set ContentItemMemberRole
insert into CMS_ContentItemMemberRole (ContentItemMemberRoleGUID, ContentItemMemberRoleContentItemID, ContentItemMemberRoleMemberRoleID)
select NewID() as ContentItemMemberRoleGUID, AllItems.InheritedMemberPermissionContentItemID as ContentItemMemberRoleContentItemID, AllItems.InheritedMemberPermissionRoleTagID as ContentItemMemberRoleMemberRoleID
from (
Select 
distinct 
InheritedMemberPermissionContentItemID,
InheritedMemberPermissionRoleTagID

from 
(
	select 
	ContentItemToSecuritySettings.ContentItemID as InheritedMemberPermissionContentItemID,
	ContentItemToSecuritySettings.RequiresAuthentication as InheritedMemberPermissionRequiresAuthentication,
	XperienceCommunity_WebPageItemRoleTag.WebPageItemRoleTagTagID as InheritedMemberPermissionRoleTagID
	 from (

		select WebPageItemContentItemID as ContentItemID, 
		case when WebPageItemMemberPermissionSettingBreakInheritance is null then null else WebPageItemMemberPermissionSettingWebPageItemID end as WebPageItemIDTaxonomyCheck,
		COALESCE(WebPageItemMemberPermissionSettingIsSecured, 0) as RequiresAuthentication

		from 
		(
			select WP1.WebPageItemContentItemID,
			COALESCE(null, 

			-- Add more if you need more levels
			MPS1.WebPageItemMemberPermissionSettingID, 
			MPS2.WebPageItemMemberPermissionSettingID, 
			MPS3.WebPageItemMemberPermissionSettingID, 
			MPS4.WebPageItemMemberPermissionSettingID, 
			MPS5.WebPageItemMemberPermissionSettingID,
			MPS6.WebPageItemMemberPermissionSettingID,
			MPS7.WebPageItemMemberPermissionSettingID,
			MPS8.WebPageItemMemberPermissionSettingID,
			MPS9.WebPageItemMemberPermissionSettingID
			
			) as MemberPermissionID
			from CMS_WebPageItem as WP1 left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS1 on WP1.WebPageItemID = MPS1.WebPageItemMemberPermissionSettingWebPageItemID and MPS1.WebPageItemMemberPermissionSettingBreakInheritance = 1
			
			-- Add more if you need more levels
			left join CMS_WebPageItem as WP2 on WP1.WebPageItemParentID = WP2.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS2 on WP2.WebPageItemID = MPS2.WebPageItemMemberPermissionSettingWebPageItemID and MPS2.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP3 on WP2.WebPageItemParentID = WP3.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS3 on WP3.WebPageItemID = MPS3.WebPageItemMemberPermissionSettingWebPageItemID and MPS3.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP4 on WP3.WebPageItemParentID = WP4.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS4 on WP4.WebPageItemID = MPS4.WebPageItemMemberPermissionSettingWebPageItemID and MPS4.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP5 on WP4.WebPageItemParentID = WP5.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS5 on WP5.WebPageItemID = MPS5.WebPageItemMemberPermissionSettingWebPageItemID and MPS5.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP6 on WP5.WebPageItemParentID = WP6.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS6 on WP6.WebPageItemID = MPS6.WebPageItemMemberPermissionSettingWebPageItemID and MPS6.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP7 on WP6.WebPageItemParentID = WP7.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS7 on WP7.WebPageItemID = MPS7.WebPageItemMemberPermissionSettingWebPageItemID and MPS7.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP8 on WP7.WebPageItemParentID = WP8.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS8 on WP8.WebPageItemID = MPS8.WebPageItemMemberPermissionSettingWebPageItemID and MPS8.WebPageItemMemberPermissionSettingBreakInheritance = 1
			left join CMS_WebPageItem as WP9 on WP8.WebPageItemParentID = WP9.WebPageItemID left join XperienceCommunity_WebPageItemMemberPermissionSetting as MPS9 on WP9.WebPageItemID = MPS9.WebPageItemMemberPermissionSettingWebPageItemID and MPS9.WebPageItemMemberPermissionSettingBreakInheritance = 1

			where WP1.WebPageItemContentItemID in (select WPI.WebPageItemContentItemID from CMS_WebPageItem WPI )
		) WebPageToPermission
		left join XperienceCommunity_WebPageItemMemberPermissionSetting on WebPageToPermission.MemberPermissionID = WebPageItemMemberPermissionSettingID
	) ContentItemToSecuritySettings
	-- using inner since this only cares about roles
	inner join XperienceCommunity_WebPageItemRoleTag on WebPageItemIDTaxonomyCheck = WebPageItemRoleTagWebPageItemID

	UNION ALL

	select 
	ContentItemID as InheritedMemberPermissionContentItemID,
	ContentItemToSecuritySettings.RequiresAuthentication as InheritedMemberPermissionRequiresAuthentication,
	XperienceCommunity_ContentFolderRoleTag.ContentFolderRoleTagTagID as InheritedMemberPermissionRoleTagID
	 from (

		select ContentFolderID as ContentFolderID, 
		case when ContentFolderMemberPermissionSettingBreakInheritance is null then null else ContentFolderMemberPermissionContentFolderID end as ContentFolderIDTaxonomyCheck,
		COALESCE(ContentFolderMemberPermissionSettingBreakInheritance, 1) as BreakInheritance,
		COALESCE(ContentFolderMemberPermissionSettingIsSecured, 0) as RequiresAuthentication

		from 
		(
			Select CF1.ContentFolderID,
			COALESCE(null, 
			
			-- Add more if you need more levels
			CFS1.ContentFolderMemberPermissionSettingID,
			CFS2.ContentFolderMemberPermissionSettingID,
			CFS3.ContentFolderMemberPermissionSettingID,
			CFS4.ContentFolderMemberPermissionSettingID,
			CFS5.ContentFolderMemberPermissionSettingID,
			CFS6.ContentFolderMemberPermissionSettingID,
			CFS7.ContentFolderMemberPermissionSettingID,
			CFS8.ContentFolderMemberPermissionSettingID,
			CFS9.ContentFolderMemberPermissionSettingID

			) as MemberPermissionID
			from CMS_ContentItem
			inner join CMS_ContentFolder as CF1 on CF1.ContentFolderID = ContentItemContentFolderID	left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS1 on CF1.ContentFolderID = CFS1.ContentFolderMemberPermissionContentFolderID and CFS1.ContentFolderMemberPermissionSettingBreakInheritance = 1
	        
			-- Add more if you need more levels
			left join CMS_ContentFolder as CF2 on CF1.ContentFolderParentFolderID = CF2.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS2 on CF2.ContentFolderID = CFS2.ContentFolderMemberPermissionContentFolderID and CFS2.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF3 on CF2.ContentFolderParentFolderID = CF3.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS3 on CF3.ContentFolderID = CFS3.ContentFolderMemberPermissionContentFolderID and CFS3.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF4 on CF3.ContentFolderParentFolderID = CF4.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS4 on CF4.ContentFolderID = CFS4.ContentFolderMemberPermissionContentFolderID and CFS4.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF5 on CF4.ContentFolderParentFolderID = CF5.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS5 on CF5.ContentFolderID = CFS5.ContentFolderMemberPermissionContentFolderID and CFS5.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF6 on CF5.ContentFolderParentFolderID = CF6.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS6 on CF6.ContentFolderID = CFS6.ContentFolderMemberPermissionContentFolderID and CFS6.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF7 on CF6.ContentFolderParentFolderID = CF7.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS7 on CF7.ContentFolderID = CFS7.ContentFolderMemberPermissionContentFolderID and CFS7.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF8 on CF7.ContentFolderParentFolderID = CF8.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS8 on CF8.ContentFolderID = CFS8.ContentFolderMemberPermissionContentFolderID and CFS8.ContentFolderMemberPermissionSettingBreakInheritance = 1
			left join CMS_ContentFolder as CF9 on CF8.ContentFolderParentFolderID = CF9.ContentFolderID left join XperienceCommunity_ContentFolderMemberPermissionSetting as CFS9 on CF9.ContentFolderID = CFS9.ContentFolderMemberPermissionContentFolderID and CFS9.ContentFolderMemberPermissionSettingBreakInheritance = 1

			where ContentItemID in (select CI.ContentItemID from CMS_ContentItem CI where CI.ContentItemID not in (Select WebPageItemContentItemId from CMS_WebPageItem))
		) ContentFolderToPermission
		left join XperienceCommunity_ContentFolderMemberPermissionSetting on ContentFolderToPermission.MemberPermissionID = ContentFolderMemberPermissionSettingID
	) ContentItemToSecuritySettings
	-- Using inner since this only cares about roles
	inner join XperienceCommunity_ContentFolderRoleTag on ContentFolderIDTaxonomyCheck = ContentFolderRoleTagContentFolderID
	inner join CMS_ContentItem on ContentItemContentFolderID = ContentItemToSecuritySettings.ContentFolderID
) Combined
) AllItems

GO

-- Update Specific Overrides if using the ReusableSchema
update CI
set ContentItemIsSecured = MemberPermissionIsSecure
from CMS_ContentItem CI
inner join CMS_ContentItemCommonData on ContentItemCommonDataContentItemID = ContentItemID
where MemberPermissionOverride = 1

insert into CMS_ContentItemMemberRole (ContentItemMemberRoleGUID, ContentItemMemberRoleContentItemID, ContentItemMemberRoleMemberRoleID)
select NEWID() as ContentItemMemberRoleGUID, ContentItemCommonDataContentItemID as ContentItemMemberRoleContentItemID, TagID as ContentItemMemberRoleMemberRoleID from (
select distinct ContentItemCommonDataContentItemID, [Identitifier] as TagGuidValue from CMS_ContentItemCommonData
cross apply OPENJSON(MemberPermissionRoleTags)
with ([Identitifier] uniqueidentifier '$.Identifier')
where MemberPermissionOverride = 1 and MemberPermissionIsSecure = 1
) items
inner join CMS_Tag on TagGuid = TagGuidValue
where CONCAT(ContentItemCommonDataContentItemID,'_',TagID) not in (select CONCAT(ContentItemMemberRoleContentItemID,'_',ContentItemMemberRoleMemberRoleID) from CMS_ContentItemMemberRole)

GO

```

## Delete Old Tables !!!CAUTION!!!

When your code is migrated and you're confident that you are no longer using the tables, and you've removed the XperienceCommunity.MemberRoles packages (and any that may use it) you can remove the following tables:

* `XperienceCommunity_ContentFolderRoleTag`
* `XperienceCommunity_ContentFolderMemberPermissionSetting`
* `XperienceCommunity_WebPageItemRoleTag`
* `XperienceCommunity_WebPageItemMemberPermissionSetting`
* `XperienceCommunity_MemberRoleTag`

You can also remove the Reusable Schema **Member Permission Configuration** `XperienceCommunity.MemberPermissionConfiguration`, then update any Generated Classes that use it's fields:

* `MemberPermissionOverride`
* `MemberPermissionIsSecure`
* `MemberPermissionRoleTags`

## Update Code

From here, make sure to look for any code that uses the old system.  You can remove the XperienceCommunity.MemberRoles packages, and if you use XperienceCommunity.Authorize.MemberRoles to version `v3.0.0` which removes the need for this.

Also make sure that as you retrieve items, anywhere where the `IsSecure` was set to true to specify that in your code retrieval, as well as apply the new `.HasAccess` method.  Checking all the content types that has an `IsSecure` true or will in the future may be wise.
