#Requires -Version 5.1
param ([string]$ModulePath, [ValidateSet('Resume-OfficeInstallation', 'Resume-OfficeMigration')][string]$Command)

$ErrorActionPreference = 'Stop'
$root = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString('N'))
$env:ProgramData = $root
$module = Import-Module $ModulePath -Force -PassThru
$runId = '0123456789abcdef0123456789abcdef'
$journalRoot = Join-Path $root 'Custom journals'
$recovery = [PSCustomObject]@{
  RunId   = $runId
  LogRoot = $journalRoot
  Path    = Join-Path $journalRoot "$runId.json"
  Record  = @{}
}

# Leave the directory absent. Both native calls must stop at the path check, before reading any journal or running ODT.
& $module {
  $script:RecoveryRoots = [Collections.Generic.List[string]]::new()

  function script:Stop-SubstrateOfficeOperation {
    [Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSUseShouldProcessForStateChangingFunctions', '', Justification = 'Records a synthetic path check in an isolated host.')]
    [CmdletBinding()]
    param ($Reason, $Message, $Diagnostic)

    if ($Diagnostic.ObjectKind -ne 'RecoveryDirectory') { throw "$Reason - $Message" }

    $script:RecoveryRoots.Add($Diagnostic.Path)
    # Supply the missing preview in the caller's response so ShouldProcess can authorize the second lookup.
    $reply = Get-Variable -Name response -Scope 1 -ValueOnly

    if ($script:RecoveryRoots.Count -eq 1) {
      $reply.Json = '{"Status":"Preview","Plan":{"MachineId":"Synthetic","Warnings":[]}}'
    }
    else { $reply.Json = '{"Status":"Blocked"}' }
  }
}

$null = $recovery | & $Command -OdtPath (Join-Path $root 'setup.exe') -Confirm:$false
$roots = @(& $module { $script:RecoveryRoots.ToArray() })

if ($roots.Count -ne 2 -or $roots[0] -cne $journalRoot -or $roots[1] -cne $journalRoot) {
  throw "Expected $journalRoot for both journal lookups, got $($roots -join ', ')."
}
