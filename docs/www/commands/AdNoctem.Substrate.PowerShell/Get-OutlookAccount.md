---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Get-OutlookAccount
---

# Get-OutlookAccount

## SYNOPSIS

Reads the accounts of the connected Outlook profile and the store each one delivers new mail into.

## SYNTAX

### __AllParameterSets

```
Get-OutlookAccount [-Namespace] <Object> [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Returns one plain record per account: display name, SMTP address, user name, raw OlAccountType with its label,
and the StoreID, display name, and file path of its delivery store.

A POP or IMAP account can deliver into an Exchange mailbox. Once you remove the Exchange account, you can no longer
open its OST. Any mail or changes that have not yet synchronized to the server are lost.

Account.DeliveryStore was added in Outlook 2010. On Outlook 2007 the read fails for every account. The same fallbacks
apply on any version when the direct read fails. Since v0.5.0, DeliveryStoreSource follows this order.

- Account. Outlook supplies the delivery store, its StoreID and its display name. A FilePath error does not change this
  result. If Outlook returns a null store, delivery stays Unresolved and the inventory skips both fallbacks.
- ProfileRecord. If reading the store, its ID or its name fails, the inventory checks the connected profile.
  Exactly one account record with a binary Delivery Store EntryID must match the account display name.
  A record with an empty ID still counts when checking for duplicate names.
  The entry ID must be nonempty and match exactly one listed StoreID.
- ProfileDefault. If there is no unique match, the inventory uses the default Inbox's nonempty StoreID.
  Only this source sets IsDeliveryStoreInferred to true. A per-account override can go undetected.
- Unresolved. The delivery fields stay empty when both fallbacks fail or the account itself is unreadable.

Check Evidence and confirm inferred or unresolved destinations in Account Settings before removing anything.

IsServerSynchronized marks providers whose folders mirror server state, so a local removal can reach the server
and other clients. MayDeferItemBodies marks providers that can leave an item as a header-only stub. Outlook 2007
backs an IMAP account with a PST, so a file extension alone cannot tell you whether the body has downloaded.
Check DownloadState before moving an item. Moving a header alone can delete the server copy without downloading the body.

No item is touched, no folder is enumerated, and no COM reference is retained. This stays readable on Outlook 2007
Exchange and OST profiles, where standard folder identity resolution is not.

Only one folder is read, and only to identify the default delivery store: GetDefaultFolder returns the Inbox and
its StoreID is taken. MAPIFolder.StoreID has been readable since Outlook 2000, so this answers where
Account.DeliveryStore does not exist. The folder is not enumerated and no item is reached through it.

Unreadable optional properties are reported in Evidence and as verbose records rather than failing the read.
The inventory also checks the current user's MAPI records for the connected profile. A matching record can identify
the delivery store even when the default Inbox cannot be read.

## EXAMPLES

### Example 1

```powershell
Get-OutlookAccount -Namespace $context.Namespace
```

### Example 2

```powershell
Get-OutlookAccount -Namespace $context.Namespace | Where-Object { $_.AccountTypeName -eq 'IMAP' }
```

## PARAMETERS

### -Namespace

Connected Outlook MAPI namespace.

```yaml
Type: System.Object
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: 0
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### CommonParameters

This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable,
-InformationAction, -InformationVariable, -OutBuffer, -OutVariable, -PipelineVariable,
-ProgressAction, -Verbose, -WarningAction, and -WarningVariable. For more information, see
[about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### System.Object

## NOTES

## RELATED LINKS
