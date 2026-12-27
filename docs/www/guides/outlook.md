# Existing Outlook PST sources

## Automation objects and synthetic tests

Namespace, store and folder inputs represent live Classic Outlook automation objects. The PowerShell adapter unwraps PSObject wrappers
around COM or CLR objects; the shared C# planner reads public CLR/COM members directly. PSCustomObject note properties and ScriptMethod
members are PowerShell extensions and do not provide that automation contract.

For tests that exercise the real planner, load C# doubles with `Add-Type` and supply public properties, fields and methods matching the
Outlook members used by the operation. The repository's
[OutlookFixture.cs](https://github.com/adnoctem/substrate/blob/main/tests/fixtures/v2/OutlookFixture.cs) and
[Outlook adapter probes](https://github.com/adnoctem/substrate/blob/main/tests/fixtures/v2/Outlook-Probe.ps1) show this approach, including
one-based collections and configurable standard-folder identities and failures. These are test fixtures, not a shipped testing API.

For script-only unit tests, mock the exported cmdlet that the consuming script calls in that script's scope. Mocking
`Get-OutlookStandardFolderIdentity` does not intercept discovery inside the compiled `Get-OutlookFolderPlan` command. Keep real-planner
fixture tests alongside script-level mocks so folder exclusions, incomplete identities and preview behavior remain covered.

## Profile inventory and store classification

`Get-OutlookAccount` and `Get-OutlookStore` read the accounts and data files of a connected profile without enumerating a folder or touching
an item. Each call reads both collections and matches accounts to stores by `StoreID` because store display names can repeat.
It also tries to read the default Inbox's `StoreID` and the current user's MAPI records for `Namespace.CurrentProfileName`.

Use them where folder discovery is unavailable. Standard-folder identities are refused for Exchange and OST stores below Outlook 2010.
Check the delivery store before removing an account. A POP or IMAP account can deliver into an Exchange mailbox.
Once you remove the Exchange account, you can no longer open its OST. Any mail or changes that have not yet synchronized
to the server are lost.

### How Substrate finds the delivery store

`Account.DeliveryStore` was added in Outlook 2010. On Outlook 2007 the read fails with `DISP_E_UNKNOWNNAME` for every account.
The same fallbacks apply whenever the read fails, regardless of the Outlook version.

Check `DeliveryStoreSource` on each account. Since v0.5.0, Substrate uses these sources in this order.

1. `Account`. Outlook returns `Account.DeliveryStore` and Substrate reads its `StoreID` and `DisplayName`. If only `FilePath`
   fails, the source stays `Account`. If Outlook explicitly returns a null store, the result is `Unresolved` and the search stops.
2. `ProfileRecord`. If reading the store, its ID or its name throws an error, Substrate checks the account's profile record.
   Substrate considers records with a binary `Delivery Store EntryID`. Exactly one must have an `Account Name` that matches
   the account's display name. A record with an empty ID still counts when checking for duplicate names.
   The entry ID must be nonempty and match exactly one listed `StoreID` in hexadecimal. Both comparisons ignore case.
3. `ProfileDefault`. Without a unique record and store match, Substrate uses the default Inbox's `StoreID` if it is nonempty.
   The store name and path can be empty if the inventory has no matching store.
4. `Unresolved`. If neither fallback works, the delivery fields stay empty. An unreadable account also gives this result.

For example, on Outlook 2007 a POP account can deliver to a PST while the default Inbox belongs to an Exchange mailbox.
A matching profile record identifies the PST even when the account cannot report its store directly.

The default comes from the Inbox that `GetDefaultFolder` returns. `MAPIFolder.StoreID` has been readable since Outlook 2000.
New mail goes to the default store unless an account has an override. Only `ProfileDefault` sets `IsDeliveryStoreInferred` to `$true`.
The store's `DeliveredFrom` lists matching accounts, including those with inferred destinations. Its `Evidence` flags inferred
delivery on available stores. Confirm inferred or unresolved destinations in Account Settings before removing an account or a data file.

### How to read the store flags

Check `IsAvailable` first. Both flags below are false for unavailable stores, even when `IsExchangeBacked` is true.

- `IsSynchronized` — changes here can reach a server and other clients. True for an OST, for any Exchange-backed store, and for a store that
  an Exchange, IMAP, HTTP or EAS account delivers into.
- `MayContainHeaderOnlyItems` — an item can still be a stub whose body is on the server, so a transfer must verify `DownloadState` first.
  True for an OST, and for a store that an IMAP, HTTP or EAS account delivers into.

**Outlook 2007 backs an IMAP account with a PST**, and that store reports `olNotExchange`. The file extension and
`ExchangeStoreType` alone can make it look like a local data file. Substrate also checks the delivering account's `AccountType`.
Moving a header-only item can delete the server copy even though its body was never downloaded.

`ExchangeStoreType` is reported raw alongside its label, and `olNotExchange` (3) is the only value that proves a store is not served by
Exchange. A store whose type the provider does not report counts as Exchange-backed, and `Evidence` records that it was unreadable rather
than letting a missing value read as local.

`Get-OutlookStore` reports `Availability` (`Available` or `Unavailable`) and `IsAvailable`. When one store or account cannot be read, the
remaining stores and accounts are still returned. An unavailable store keeps any readable evidence, leaves unreadable identity fields
empty, and never claims synchronization or local-file status; callers must skip its root instead of parsing `Evidence` text. Delivery
correlation by StoreID remains intact for every readable store. A failure of the profile-wide `Stores` or `Accounts` collection itself is
still an error, because there is no partial enumeration to continue.

## Folder discovery and incomplete plans

`Get-OutlookFolderPlan` tolerates individual standard-folder lookup failures. For example, a provider error for
`SuggestedContacts` leaves the resolved Inbox and ordinary mail folders usable. A provider-reported missing folder is `Absent`.
Unsupported lookups are `Unavailable`. Other COM lookup failures are `Unresolved` and retain the exact HRESULT.
The planner looks up the selected path without requesting creation of missing folders.

Warnings identify the folder kind, StoreID and provider error. Unknown excluded identities are handled conservatively: branches that could
be the protected folder receive `IncompleteIdentity:<kinds>` with `Process` and `Traverse` false. Known identities and default item types
constrain these matches, without guessing from localized names. An unknown mail-folder identity can therefore prevent processing ordinary
branches too. The root remains traversable, but its own items are skipped when classification is incomplete.
A successful plan can still omit branches. Review both warnings and plan rows. `-Include` defaults to `Inbox`.
Custom exclusions and search-folder exclusions still apply. Planning fails if the selected path crosses a blocked folder.

The default selection requires Inbox by identity and fails with store/error details if it cannot resolve it. For an archive without Inbox,
use an explicit existing `-FolderName` or `-FolderName ''` for the root. Use `-Recurse` to include children.
Source access and identity-integrity failures still fail planning. Keep destination and transfer error handling in place.
The plan contains scalar metadata only and performs no item transfers.

## PST attachment lifetime

`Open-OutlookPstStore -Namespace $context.Namespace -LiteralPath <existing.pst>` reuses a matching attachment or temporarily attaches the
existing file. `Close-OutlookPstStore -Context $source` releases its root and removes only the attachment that Open created, identified by
StoreID and normalized file path. Existing attachments keep their names and remain attached. Neither helper releases the borrowed MAPI
namespace/application, changes the default store, or deletes, renames, repairs or compacts the file. Destination creation through
`Add-OutlookStoreRoot` remains unchanged and uses Unicode.

The live context has `Path`, `StoreId`, `DisplayName`, `Root`, `Namespace`, `AttachedByCall` and `Closed`, with type name
`PSFoundation.OutlookPstStoreContext`. Report only the scalar fields; do not serialize the context or modify its private `_State`. Release
all child folder/item references before closing. The creating caller must keep its context alive until overlapping users finish; these
contexts are not reference-counted attachment leases.

```powershell
$source = $null
try {
  $source = Open-OutlookPstStore -Namespace $context.Namespace -LiteralPath '.\Combined archive.pst'
  if ($null -ne $source) {
    Get-OutlookFolderPlan -Namespace $context.Namespace -StoreRoot $source.Root -FolderName '' -Recurse
    # Compare normalized source/destination paths and StoreIDs before transferring.
    $source | Select-Object Path, StoreId, DisplayName, AttachedByCall
  }
}
finally {
  if ($null -ne $source) { Close-OutlookPstStore -Context $source }
}
```

Open honors ShouldProcess. A suppressed or declined attachment produces no context. A pre-existing match still returns a context.
Multiple matches fail. Close the context on the thread that opened it. Close is required cleanup. It performs no second confirmation
and inherited WhatIf cannot suppress detachment or release. Close marks the context closed and releases its root even when detachment
fails. It throws an error naming the path, and the attachment may remain. A second Close does nothing. Consumers should include cleanup
failure in their reports without hiding the original processing error.

An explicitly documented wrapper preview may need a temporary attachment to inspect messages. Only that source-opening call may use
`-WhatIf:$false -Confirm:$false`, followed by Close in finally. Destination creation and message transfer retain preview suppression.
Outlook can update PST metadata during inspection, so this is not byte-preserving or offline parsing. User/profile/elevation checks and
source/destination separation remain consumer responsibilities.

Sources must be existing writable local PST files. Relative paths resolve against PowerShell's current location; matching ignores Windows
path case and expands short names. UNC/mapped network sources and reparse-point traversal are rejected; unreadable nonempty store paths
block inspection rather than imply absence. Hard-link aliases are not detected. While a context is open, do not replace or
delete the source file or change the profile's attachments. The file or profile can change between checks of the path and StoreID.

The helpers use [AddStore](https://learn.microsoft.com/en-us/office/vba/api/outlook.namespace.addstore) for existing files without selecting
a creation format, and [RemoveStore](https://learn.microsoft.com/en-us/office/vba/api/outlook.namespace.removestore) only for profile
detachment. No format conversion is requested. Automated tests use synthetic files and mocked COM; native attach/reuse/detach, preview,
duplicate display names and existing ANSI/Unicode PSTs still need disposable-file validation. No splitting or transfer engine is included.
