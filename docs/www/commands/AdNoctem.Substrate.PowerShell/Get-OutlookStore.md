---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Get-OutlookStore
---

# Get-OutlookStore

## SYNOPSIS

Reads the data files of the connected Outlook profile with the accounts that depend on each one.

## SYNTAX

### __AllParameterSets

```
Get-OutlookStore [-Namespace] <Object> [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Returns one plain record per store: display name, StoreID, file path, backing file format, Availability, raw
OlExchangeStoreType with its label, file size, and the display names of the accounts that deliver new mail there.
Delivery is correlated by StoreID, because two data files can share a display name.
DeliveredFrom can include inferred destinations. Check DeliveryStoreSource on Get-OutlookAccount before removing a store.
If the direct read fails, a unique profile record and store match takes precedence over the profile default.

Availability is Available or Unavailable. When one store or account cannot be read, the remaining ones are still
returned. An unavailable store keeps any readable evidence, leaves unreadable identity fields empty, and never
claims synchronization or local-file status; skip its root instead of parsing Evidence text. A failure of the
profile-wide Stores or Accounts collection itself remains an error.

IsSynchronized states that changes here can reach a server and other clients. MayContainHeaderOnlyItems states
that an item can still be a stub, so a transfer must verify each body first. Both are decided from the owning
accounts as well as the file, because an Outlook 2007 IMAP store is a PST that reports olNotExchange: neither the
extension nor the Exchange store type distinguishes it from an ordinary local data file.

olNotExchange (3) is the only value that proves a store is not served by Exchange. A store whose type the provider
does not report counts as Exchange-backed, and Evidence says so.

The inventory also reads the default Inbox's StoreID and the current user's MAPI records for the connected profile.
No folder is enumerated, no item is touched, and no COM reference is retained. SizeBytes is null for an unavailable
store or an absent or unreadable file. Outlook holding the file open does not prevent the length read.

## EXAMPLES

### Example 1

```powershell
Get-OutlookStore -Namespace $context.Namespace
```

### Example 2

```powershell
Get-OutlookStore -Namespace $context.Namespace | Where-Object { $_.MayContainHeaderOnlyItems }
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
