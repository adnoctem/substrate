#Requires -Version 5.1
param ([Parameter(Mandatory = $true)][string]$ModulePath)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath
$fixture = Join-Path $PSScriptRoot 'VerifiedDownloadFixture.cs'
if ($PSVersionTable.PSEdition -eq 'Desktop') {
  Add-Type -Path $fixture -ReferencedAssemblies System.Net.Http, System, System.Core
}
else { Add-Type -Path $fixture }

function Invoke-RejectedDownload {
  param ([hashtable]$Parameters, [string]$ErrorId = 'VerifiedDownloadFailed')
  $caught = $null
  try { $null = Save-VerifiedDownload @Parameters }
  catch { $caught = $_ }
  if (-not $caught -or $caught.FullyQualifiedErrorId -notlike "$ErrorId*") { throw "Expected $ErrorId but got $caught." }
}

$root = Join-Path ([IO.Path]::GetTempPath()) ('Substrate verified download ' + [guid]::NewGuid().ToString('N'))
$null = [IO.Directory]::CreateDirectory($root)
$handler = New-Object SubstrateDownloadFixture.Handler
$client = [Net.Http.HttpClient]::new($handler)
$pipeline = $null
try {
  $destination = Join-Path $root 'payload.bin'
  $request = @{
    Uri             = 'https://example.invalid/tool.bin'
    DestinationPath = $destination
    TrustedSha256   = [SubstrateDownloadFixture.Handler]::Digest
    MaximumBytes    = 1024
    TimeoutSeconds  = 5
    HttpClient      = $client
  }
  $calls = $handler.Calls
  $output = @(Save-VerifiedDownload @request -WhatIf -PassThru)
  if ($output.Count -ne 0 -or $handler.Calls -ne $calls -or (Test-Path -LiteralPath $destination)) { throw 'WhatIf performed IO or returned an artifact.' }
  Push-Location $root
  try {
    $relative = $request.Clone()
    $relative.DestinationPath = 'payload.bin'
    $file = Save-VerifiedDownload @relative -PassThru -Confirm:$false
  }
  finally { Pop-Location }
  if ($file -isnot [IO.FileInfo] -or [IO.File]::ReadAllText($file.FullName) -ne 'synthetic verified download') { throw 'Verified relative-path publication failed.' }
  if ($handler.Disposed) { throw 'The borrowed HttpClient was disposed.' }

  $calls = $handler.Calls
  Invoke-RejectedDownload -Parameters $request
  if ($handler.Calls -ne $calls) { throw 'An existing destination caused a network request without Overwrite.' }
  $request.Overwrite = $true
  $output = @(Save-VerifiedDownload @request)
  if ($output.Count -ne 0) { throw 'Default output was not silent.' }

  [IO.File]::WriteAllText($destination, 'existing content')
  foreach ($failure in @('Hash', 'Size', 'Http', 'Credentials', 'Provider', 'Cancelled')) {
    $invalid = $request.Clone()
    switch ($failure) {
      Hash { $invalid.TrustedSha256 = '0' * 64 }
      Size { $invalid.MaximumBytes = 1 }
      Http { $invalid.Uri = 'http://example.invalid/tool.bin' }
      Credentials { $invalid.Uri = 'https://synthetic:placeholder@example.invalid/tool.bin' }
      Provider { $invalid.DestinationPath = 'HKCU:\Software\SyntheticDownload' }
      Cancelled { $invalid.CancellationToken = [Threading.CancellationToken]::new($true) }
    }
    $errorId = if ($failure -eq 'Cancelled') { 'VerifiedDownloadCancelled' } else { 'VerifiedDownloadFailed' }
    Invoke-RejectedDownload -Parameters $invalid -ErrorId $errorId
    if ([IO.File]::ReadAllText($destination) -ne 'existing content' -or @(Get-ChildItem -LiteralPath $root -Force).Count -ne 1) { throw "Failed $failure validation changed the destination or left temporary files." }
  }

  $handler.Mode = 'Wait'
  $timeout = $request.Clone()
  $timeout.TimeoutSeconds = 1
  Invoke-RejectedDownload -Parameters $timeout -ErrorId 'VerifiedDownloadCancelled'
  if ([IO.File]::ReadAllText($destination) -ne 'existing content' -or @(Get-ChildItem -LiteralPath $root -Force).Count -ne 1) { throw 'Timeout changed the destination or left temporary files.' }

  $handler.Reading.Reset()
  $pipeline = [powershell]::Create()
  $null = $pipeline.AddScript({
      param ($module, $parameters)
      Import-Module $module
      Save-VerifiedDownload @parameters
    }).AddArgument($ModulePath).AddArgument($request)
  $pending = $pipeline.BeginInvoke()
  if (-not $handler.Reading.Wait(10000)) { throw 'The cancellable body read did not start.' }
  $pipeline.Stop()
  try { $null = $pipeline.EndInvoke($pending) }
  catch {
    if ($_.Exception.InnerException -isnot [Management.Automation.PipelineStoppedException]) { throw }
  }
  if ([IO.File]::ReadAllText($destination) -ne 'existing content' -or @(Get-ChildItem -LiteralPath $root -Force).Count -ne 1) { throw 'Pipeline cancellation changed the destination or left temporary files.' }
  if ($handler.Disposed) { throw 'Cancellation disposed the borrowed HttpClient.' }

  $handler.Mode = 'Content'
  $response = $client.GetAsync('https://example.invalid/still-owned').GetAwaiter().GetResult()
  $response.Dispose()
}
finally {
  if ($pipeline) { $pipeline.Dispose() }
  $client.Dispose()
  $handler.Reading.Dispose()
  Get-ChildItem -LiteralPath $root -Force -File | Remove-Item -Force
  Remove-Item -LiteralPath $root -Force
}
