#Requires -Version 5.1
param ([Parameter(Mandatory = $true)][string]$ModulePath)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath
$target = 'HKCU:\Synthetic\Setting'
$changed = @('Created', 'Updated', 'Removed')
$unchanged = @('Unchanged', 'AlreadyExists', 'NotFound', 'KeyNotFound')
foreach ($status in ($changed + $unchanged)) {
  $operation = [pscustomobject]@{ Path = 'HKCU:\Synthetic'; Name = 'Setting'; Status = $status }
  $result = $operation | ConvertTo-RegistryOperationResult -Target $target -Action 'SetValue' -Scope 'CurrentUser' -Detail 'Synthetic'
  if ($result.Status -cne $status -or $result.Target -ne $target -or $result.Source -ne 'Registry' -or $result.Scope -ne 'CurrentUser' -or $result.Detail -ne 'Synthetic') { throw "Lost fields for $status." }
  if ($result.Changed -ne ($status -in $changed) -or $result.AlreadyCompliant -ne ($status -in $unchanged)) { throw "Incorrect change flags for $status." }
}
$result = ConvertTo-RegistryOperationResult -InputObject @{ Status = 'Unchanged' } -Target $target -Action 'SetValue'
if ($result.Status -ne 'Unchanged') { throw 'Dictionary results are not supported.' }
$results = @(
  [pscustomobject]@{ Status = 'Created' }
  [pscustomobject]@{ Status = 'Unchanged' }
) | ConvertTo-RegistryOperationResult -Target $target -Action 'SetValue'
if (@($results).Count -ne 2) { throw 'Pipeline results were lost.' }

foreach ($reason in @('WhatIf', 'Declined')) {
  $result = ConvertTo-RegistryOperationResult -Target $target -Action 'SetValue' -Skipped -SkippedReason $reason
  if ($result.Status -ne 'Skipped' -or $result.SkippedReason -ne $reason -or $result.Changed -ne $false -or $result.PSObject.Properties['AlreadyCompliant']) { throw 'Skipped outcomes imply compliance.' }
}
$result = ConvertTo-RegistryOperationResult -Target $target -Action 'SetValue' -ErrorMessage 'Synthetic access failure'
if ($result.Status -ne 'Failed' -or $result.Error -ne 'Synthetic access failure' -or $result.PSObject.Properties['Changed'] -or $result.PSObject.Properties['AlreadyCompliant']) { throw 'Failed outcomes falsely imply atomicity.' }

foreach ($inputValue in @($null, [pscustomobject]@{ Status = 'Unknown' }, [pscustomobject]@{ Path = $target })) {
  $failed = $false
  try { ConvertTo-RegistryOperationResult -InputObject $inputValue -Target $target -Action 'SetValue' }
  catch { $failed = $_.FullyQualifiedErrorId -like 'InvalidRegistryOperationOutcome*' }
  if (-not $failed) { throw 'Ambiguous outcomes were accepted.' }
}
$failed = $false
try { ConvertTo-RegistryOperationResult -Target $target -Action 'SetValue' -Skipped:$false -SkippedReason 'WhatIf' }
catch { $failed = $true }
if (-not $failed) { throw 'False skip was accepted.' }
