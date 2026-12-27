# Upgrading `substrate`

The module requires Windows PowerShell 5.1 or PowerShell 7 on x64 Windows, and the NuGet libraries target .NET Standard 2.0
with an additional .NET Framework 4.8 build for some domains.

## Before you upgrade

1. Keep the previous version and back up any configuration, Office journals and media you plan to move. If you skip releases,
   follow the sections that apply to you from oldest to newest. Releases without a section need no changes.
2. Pin the same release for `AdNoctem.Substrate.PowerShell` and all the `AdNoctem.Substrate.*` NuGet packages you reference.
   In PowerShell, update `-RequiredVersion` on installation and import and any `RequiredVersion` in `#Requires`.
   In C#, update the package versions in your project or central package file.
3. [Install the module][install] and import it in a fresh process. Check `(Get-Module AdNoctem.Substrate.PowerShell).Version`.
   For C#, run `dotnet restore` and `dotnet build`. AppX and Store operations require the x64 .NET Framework 4.8 helper
   on Windows. Try your usual workflow on a recoverable machine before deploying.

These upgrades have not been verified on a live installation.

## From v0.5.5 to v0.5.6

**PowerShell and C#** - If you use `Get-OutlookAccount`, `Get-OutlookStore` or `OutlookManager.GetProfileInventory`,
check the delivery store again before removing an account or data file. An empty recorded ID can no longer match an
unavailable store with an empty ID. In that case, `DeliveryStoreSource` changes from `ProfileRecord` to `ProfileDefault`
or `Unresolved`. Confirm the destination in Account Settings before proceeding.

If you parse `Evidence`, update checks for duplicate store IDs and inferred delivery. Account evidence now distinguishes
multiple matches from a missing store. The store warning applies only to inferred destinations. Use `DeliveryStoreSource`
and `IsDeliveryStoreInferred` to identify those accounts.

## From v0.5.4 to v0.5.5

**PowerShell** - v0.5.5 fixes the missing journal path in `Resume-OfficeInstallation` and `Resume-OfficeMigration`.
If a run is pending, leave its journal in place. In a fresh session with v0.5.5, use the original run ID and journal
directory on the same machine. For an installation, supply the path to the Office Deployment Tool (ODT) and preview
the remaining work.

```powershell
$recovery = Get-OfficeDeploymentRecovery -RunId $runId -LogRoot $originalLogRoot
$recovery | Resume-OfficeInstallation -OdtPath $odtPath -WhatIf
```

For a migration, use `Resume-OfficeMigration` instead. Review the plan, especially any remaining removals.
Only repeat without `-WhatIf` if the status is `Preview` and the scope is correct. Stop if validation fails or
the operation is blocked. A completed run needs no replay.

In offline simulations, the recovery manager resumed schema-1 journals from v0.3.2 and v0.5.4 for an installation
interrupted during media staging and a migration interrupted after confirmed removal. Both used matching synthetic
media and inventory. For media prepared before v0.4, check the [manifest name](#update-paths-and-names).
Recovery cannot replay an uncertain installer phase or resume a schema-2 pilot journal.

## From v0.5.2 to v0.5.3

**PowerShell** - If you omit `-HivePath` on `Mount-DefaultUserHive`, check the `Default` value under
`HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList`. If it is missing or blank, the command uses
`Users\Default` on the system drive. Stop before writing if the selected hive is wrong. Pass the intended absolute path explicitly.

| Default or result                                                         | Before                                   | After                                          |
| ------------------------------------------------------------------------- | ---------------------------------------- | ---------------------------------------------- |
| `Mount-DefaultUserHive`                                                   | `%SystemDrive%\Users\Default\NTUSER.DAT` | `NTUSER.DAT` in the configured default profile |
| `ConvertTo-RegistrySettingResult` action on apply with a null `Preferred` | `SetValue`                               | `RemoveValue`                                  |

Update filters on `Action` or `Status`. When auditing removal, `ConvertTo-RegistrySettingResult` reports `Removed` if
the value is absent and `Failed` if it remains. The command only audits the change.

## From v0.5.0 to v0.5.1

**PowerShell and C#** - If you retry canceled work, check `Cancelled` alongside `ExitCode` on `Invoke-SafeProcess -AsResult`
or `ProcessResult`. A stop request just before exit can now set `Cancelled` even if the child exited successfully.
Check what the child completed before retrying.

If you restrict Office Deployment Tool downloads by file, check `Resolve-OfficeDeploymentToolSource` or `OdtSource.Reviewed`.
Stop if the new default download is outside your approved sources.

| Before                                 | After                                  |
| -------------------------------------- | -------------------------------------- |
| `officedeploymenttool_20326-20112.exe` | `officedeploymenttool_20527-20150.exe` |

## From v0.4 to v0.5

**PowerShell and C#** - If you use `Get-OutlookAccount` or `OutlookManager.GetProfileInventory`, handle `ProfileRecord` in
`DeliveryStoreSource`. When Outlook cannot report delivery directly, a unique match in the profile records takes precedence
over `ProfileDefault`. This can change the delivery store on Outlook 2007. Check the account-to-store mapping again before
removing a store. Stop if the destination is unresolved or unexpected.

## From v0.4.0 to v0.4.1

**PowerShell** - Check scheduled tasks and wrappers that run scripts with `powershell -File` or `pwsh -File` and load
the module through `#Requires -Modules`. An explicit `exit 23`, for example, now returns 23 where it could previously
return 0. Check the script's exit codes before enabling retries. Investigate any newly visible failures.

If you copy module files individually, update your file list or replace the whole package.

| Before                | After                                                               |
| --------------------- | ------------------------------------------------------------------- |
| Separate `compat.ps1` | Compatibility functions inside `AdNoctem.Substrate.PowerShell.psm1` |

## From v0.3 to v0.4

### Check Office recovery before moving files

**PowerShell and C#** - Finish active Office deployments before switching versions. Old and new processes use different
mutex names and can run concurrently. Leave journals in place if any are unreadable or a run is unfinished.

**PowerShell** - In v0.4.0 through v0.5.4,
`Resume-OfficeInstallation` and `Resume-OfficeMigration` can fail with `A filesystem path is required.` even with `-WhatIf`.
They do not pass the recovery object's `LogRoot` to the underlying operation. For a pending run, use the
[v0.5.5 recovery steps](#from-v054-to-v055). Do not use `Move-OfficeRecovery` to relocate a pending run.
That command permanently retires the journal.

### Update paths and names

| Caller                                                                           | Before                                                       | After                                 |
| -------------------------------------------------------------------------------- | ------------------------------------------------------------ | ------------------------------------- |
| PowerShell, default `-Name` for `Get-SystemPaths` and `Write-OperationResultLog` | `PSFoundation`                                               | `winkit`                              |
| PowerShell, default operation logs                                               | `%TEMP%\PSFoundation\logs`                                   | `%TEMP%\winkit\logs`                  |
| PowerShell, `Install-LGPO -Destination`                                          | `%ProgramData%\PSFoundation\tools`                           | `%ProgramData%\winkit\tools`          |
| PowerShell, `Test-LGPOInstalled -Path` and `Invoke-LGPO -LgpoExe`                | `%ProgramData%\AdNoctem.Substrate.PowerShell\tools\LGPO.exe` | `%ProgramData%\winkit\tools\LGPO.exe` |
| PowerShell, Office `-LogRoot` default                                            | `%ProgramData%\PSFoundation-Office`                          | `%ProgramData%\winkit-Office`         |
| Both, Office media manifest                                                      | `psfoundation-office-media.json`                             | `winkit-office-media.json`            |
| Both, Office deployment mutex                                                    | `Global\PSFoundation.OfficeDeployment`                       | `Global\winkit.OfficeDeployment`      |
| Both, package cancellation event prefix                                          | `Local\PSFoundation.Package.Cancel.`                         | `Local\winkit.Package.Cancel.`        |

**PowerShell** - Compare `Get-SystemPaths -Name PSFoundation` with `Get-SystemPaths` for each affected user. Move the data
you still need or pass the old names and paths explicitly. Update log collectors and check that all three LGPO commands
use the same executable. Stop if both locations contain data and reconcile them before continuing.

If you use winkit, its [repair script][repair] can move legacy directories and rename media manifests once per machine.
Check the script's module requirement first (winkit v3.5.6 pins Substrate v0.5.3). From the winkit root, preview the moves
with `.\scripts\Maintenance\Repair-LegacyPaths.ps1 -DryRun` in an elevated session. Resolve any refusals before running
without `-DryRun`. Check the separate `AdNoctem.Substrate.PowerShell\tools` path yourself.

**C#** - Rebuild code that uses `OfficeMediaManifest.FileName` because the compiler embeds its value.
Check the journal root you pass to `OfficeDeploymentOptions` if you share journals with PowerShell.

**PowerShell and C#** - Rename the schema-2 manifest in each media root if it still has the old name. Check
`Valid` with `Test-OfficeDeploymentMedia -SourcePath` or `OfficeMediaManager.Inspect`. Stop if validation fails.
A missing manifest can yield `ReprepareMedia`.

### Review Office and Outlook results

**PowerShell and C#** - Recheck Office installation plans. A missing Click-to-Run `ExcludedApps` value now means an empty
exclusion list. For incomplete verification, handle `VerificationUnknown` in place of `RecoveryRequired` and inspect
`Warnings`. If recovery reports `StaleRecoveryState`, stop and compare `RecoveryDivergence` with the installed products
before making a new plan. The wrapper exit code is 1 even though `RecoveryRequired` is false.

**C#** - If you handle malformed or neutral language IDs from `OfficeRegistryReader.ReadOperatingSystemLanguage()`,
catch `OfficeException` with reason `LocaleDiscoveryFailed`. Correct the language source before proceeding.

**PowerShell and C#** - `Get-OutlookStore`, `Get-OutlookAccount` and `OutlookManager.GetProfileInventory` can return
placeholders for unreadable entries. Check `IsAvailable` on stores and `Evidence` on accounts. Stop if the entries you need
are unreadable. An empty path does not establish that a store is local.

## From v0.3.0 to v0.3.1

**C# and PowerShell 7** - If you publish generated press releases, review links in HTML and DOCX before publication.
Plain HTTP and HTTPS URLs in rich text and specification rows become clickable. Remove unintended destinations from
the source before publishing.

## From v0.2.0 to v0.2.1

**PowerShell and C#** - If you rely on `Get-OutlookAccount` or `OutlookManager.GetProfileInventory`, a populated delivery
store ID can now come from the profile default when Outlook cannot report the account's store. Check `DeliveryStoreSource`
and `IsDeliveryStoreInferred`. For `ProfileDefault` or `Unresolved`, confirm the destination before removing an account or
data file. An account override may be invisible.

<!-- File references -->

[install]: ../README.md#installation

<!-- General links -->

[repair]: https://github.com/adnoctem/winkit/blob/v3.5.6/scripts/Maintenance/Repair-LegacyPaths.ps1
