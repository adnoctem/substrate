---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Test-PendingReboot
---

# Test-PendingReboot

## SYNOPSIS

Returns whether the machine has a pending reboot, and which indicators
triggered.

## SYNTAX

### __AllParameterSets

```
Test-PendingReboot [-Session <PSSession>] [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Checks ten independent read-only registry/WMI indicators of a pending
reboot:

1. CBS RebootPending key presence
2. CBS servicing state (RebootInProgress / PackagesPending)
3. PendingFileRenameOperations value
4. PendingFileRenameOperations2 value
5. DVDRebootSignal value under RunOnce
6. Netlogon JoinDomain / AvoidSpnSet values (pending domain join)
7. Windows Update RebootRequired / PostRebootReporting values
8. SCCM/MECM client SDK DetermineIfRebootPending (no-op when the client is not installed)
9. Computer rename queued (ActiveComputerName differs from ComputerName)
10. Win32_ComputerSystem.PendingSystemReboot

The session check runs a read-only probe on the target using built-in Windows PowerShell commands. Only Boolean evidence is returned to the calling module. Substrate is required on the caller alone. The target must allow registry and CIM reads. Missing Configuration Manager infrastructure is optional. Failed reads, disconnected sessions and incomplete responses raise errors. Remote checks use CBS and Windows Update subkeys and ignore empty pending rename lists.

## EXAMPLES

### Example 1

```powershell
Test-PendingReboot
```

A machine without pending indicators returns PendingReboot = False and an empty Indicators collection.

### Example 2

```powershell
$session = New-PSSession -ComputerName 'server01'
try {
  Test-PendingReboot -Session $session -ErrorAction Stop
}
finally {
  Remove-PSSession -Session $session
}
```

Check a newly provisioned server before proceeding with a role installation.

## PARAMETERS

### -Session

An open PSSession to a Windows target. The caller retains the session. Omit this parameter to check the local computer.

```yaml
Type: System.Management.Automation.Runspaces.PSSession
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: false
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

### System.Management.Automation.PSObject

## NOTES

The result contains PendingReboot and Indicators. The local compatibility check writes probe failures to the verbose stream. Use RebootManager.GetStatus for detailed local evidence.

## RELATED LINKS
