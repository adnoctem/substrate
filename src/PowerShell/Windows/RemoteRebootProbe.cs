using System;
using System.Collections.Generic;
using System.Management.Automation;
using AdNoctem.Substrate.Windows;

namespace AdNoctem.Substrate.PowerShell.Windows;

/// <summary>Reads evidence through the caller's session without installing Substrate on the target.</summary>
internal static class RemoteRebootProbe
{
    // Only named Boolean observations cross the session boundary. File paths and registry
    // contents stay on the target. Pass the session as an argument to this fixed script.
    private const string Query = """
        param($Target)
        Microsoft.PowerShell.Core\Invoke-Command -Session $Target -ErrorAction Stop -ScriptBlock {
          $ErrorActionPreference = 'Stop'
          $cbs = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing'
          $update = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update'
          $system = 'HKLM:\SYSTEM\CurrentControlSet'
          $manager = Get-ItemProperty -LiteralPath "$system\Control\Session Manager"
          $runOnce = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\RunOnce'
          $netlogon = "$system\Services\Netlogon"
          $names = "$system\Control\ComputerName"
          $active = Get-ItemPropertyValue -LiteralPath "$names\ActiveComputerName" -Name ComputerName
          $configured = Get-ItemPropertyValue -LiteralPath "$names\ComputerName" -Name ComputerName
          if (-not $active -or -not $configured -or -not $manager) {
            throw 'The target did not return the required registry data.'
          }

          $dvd = $false
          if (Test-Path -LiteralPath $runOnce) {
            $dvd = (Get-Item -LiteralPath $runOnce).GetValueNames() -contains 'DVDRebootSignal'
          }
          $join = $false
          if (Test-Path -LiteralPath $netlogon) {
            $values = (Get-Item -LiteralPath $netlogon).GetValueNames()
            $join = $values -contains 'JoinDomain' -or $values -contains 'AvoidSpnSet'
          }

          $clientPending = $false
          try {
            $client = Invoke-CimMethod -Namespace 'root\ccm\clientsdk' -ClassName CCM_ClientUtilities -MethodName DetermineIfRebootPending -OperationTimeoutSec 60
            if ($client.ReturnValue -ne 0 -or $client.RebootPending -isnot [bool]) {
              throw 'The Configuration Manager restart check failed.'
            }
            $clientPending = $client.RebootPending -or $client.IsHardRebootPending
          }
          catch [Microsoft.Management.Infrastructure.CimException] {
            if ($_.Exception.NativeErrorCode -notin 'InvalidNamespace', 'InvalidClass') {
              throw
            }
          }
          $computer = Get-CimInstance -ClassName Win32_ComputerSystem -OperationTimeoutSec 60
          if (-not $computer) { throw 'Computer inventory was unavailable.' }

          $first = $manager.PSObject.Properties['PendingFileRenameOperations']
          $second = $manager.PSObject.Properties['PendingFileRenameOperations2']
          $systemPending = $computer.PSObject.Properties['PendingSystemReboot']
          [pscustomobject]@{
            CBSRebootPending = Test-Path -LiteralPath "$cbs\RebootPending"
            CBSServicingState = (Test-Path -LiteralPath "$cbs\RebootInProgress") -or (Test-Path -LiteralPath "$cbs\PackagesPending")
            PendingFileRenameOperations = $null -ne $first -and ($first.Value -join '').Trim().Length -gt 0
            PendingFileRenameOperations2 = $null -ne $second -and ($second.Value -join '').Trim().Length -gt 0
            DVDRebootSignal = $dvd
            NetlogonJoin = $join
            WindowsUpdate = (Test-Path -LiteralPath "$update\RebootRequired") -or (Test-Path -LiteralPath "$update\PostRebootReporting")
            SCCMClient = $clientPending
            ComputerRename = $active -ne $configured
            CIMPendingReboot = $null -ne $systemPending -and [bool]$systemPending.Value
          }
        }
        """;

    public static string[] Read(
        CommandInvocationIntrinsics commands,
        System.Management.Automation.Runspaces.PSSession session
    )
    {
        // Windows PowerShell 5.1 discards the arguments of the string overload.
        var response = commands.InvokeScript(true, ScriptBlock.Create(Query), null, session);
        if (response.Count != 1)
            throw new InvalidOperationException("Expected one reboot status from the target.");

        var pending = new List<string>();
        foreach (var name in Enum.GetNames(typeof(RebootIndicator)))
        {
            if (!(response[0].Properties[name]?.Value is bool detected))
                throw new InvalidOperationException(
                    "Missing or invalid target reboot indicator: " + name
                );

            if (detected)
                pending.Add(name);
        }
        return pending.ToArray();
    }
}
