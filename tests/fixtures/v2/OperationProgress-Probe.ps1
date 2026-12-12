#Requires -Version 5.1
param ([Parameter(Mandatory = $true)][string]$ModulePath)

$ErrorActionPreference = 'Stop'
$pipeline = [powershell]::Create()
try {
  $null = $pipeline.AddScript({
      param ($module)
      $ErrorActionPreference = 'Stop'
      Import-Module $module
      $parent = New-OperationProgress -Activity 'Synthetic work' -Id 10 -IntervalMilliseconds 60000
      $child = New-OperationProgress -Activity 'Synthetic child' -Id 11 -ParentId 10 -IntervalMilliseconds 60000
      try {
        Write-OperationProgress $parent -Status 'Starting'
        Write-OperationProgress $parent -Status 'Suppressed' -Current 1 -Total 2
        Write-OperationProgress $child -Status 'Child'
        Write-OperationProgress $parent -Status 'Forced' -Current 3 -Total 2 -Force
        Write-OperationProgress $child -Status 'Half' -Current 1 -Total 2 -Force
        throw 'Synthetic operation failure'
      }
      catch {
        if ($_.Exception.Message -ne 'Synthetic operation failure') { throw }
      }
      finally {
        Write-OperationProgress $child -Completed
        Write-OperationProgress $parent -Completed
        Write-OperationProgress $parent -Completed
      }
      if (-not $parent.IsCompleted -or -not $child.IsCompleted) { throw 'Completion state was lost.' }
      $failed = $false
      try { Write-OperationProgress $parent -Status 'Late update' }
      catch { $failed = $true }
      if (-not $failed) { throw 'A completed context accepted an update.' }
      $immediate = New-OperationProgress -Activity 'Unthrottled' -Id 12 -IntervalMilliseconds 0
      Write-OperationProgress $immediate -Current 0 -Total 0
      Write-OperationProgress $immediate -Current 0 -Total 1
      Write-OperationProgress $immediate -Current ([long]::MaxValue) -Total ([long]::MaxValue)
      Write-OperationProgress $immediate -Completed
      $failed = $false
      try { New-OperationProgress -Activity 'Invalid parent' -Id 10 -ParentId 10 }
      catch { $failed = $true }
      if (-not $failed) { throw 'An invalid parent ID was accepted.' }
    }).AddArgument($ModulePath)
  $output = @($pipeline.Invoke())
  if ($pipeline.Streams.Error.Count -gt 0) { throw ($pipeline.Streams.Error | Out-String) }
  if ($output.Count -ne 0) { throw 'Progress leaked onto the success stream.' }
  $records = @($pipeline.Streams.Progress)
  if ($records.Count -ne 10) { throw "Expected 10 progress records, got $($records.Count)." }
  if ($records[0].PercentComplete -ne -1 -or $records[0].ActivityId -ne 10) { throw 'Initial unknown-total progress was incorrect.' }
  if ($records[1].ParentActivityId -ne 10 -or $records[1].ActivityId -ne 11) { throw 'Child progress lost its IDs.' }
  if ($records[2].PercentComplete -ne 100 -or $records[3].PercentComplete -ne 50) { throw 'Forced percentages were incorrect.' }
  if ($records[4].RecordType -ne 'Completed' -or $records[5].RecordType -ne 'Completed') { throw 'Completion was throttled.' }
  if ($records[6].PercentComplete -ne -1 -or $records[7].PercentComplete -ne 0 -or $records[8].PercentComplete -ne 100) { throw 'Unthrottled percentages were incorrect.' }
}
finally { $pipeline.Dispose() }
