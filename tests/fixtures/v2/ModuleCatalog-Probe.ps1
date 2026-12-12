#Requires -Version 5.1
param (
  [Parameter(Mandatory = $true)]
  [AllowEmptyCollection()]
  [string[]]$Name,
  [switch]$IncludeAlias
)

$ErrorActionPreference = 'Stop'
$repository = Split-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) -Parent
$expected = @(
  foreach ($catalog in @('compiled-commands.psd1', 'compatibility-commands.psd1')) {
    (Import-PowerShellDataFile (Join-Path $repository "tools/$catalog")).Values | ForEach-Object { $_ }
  }
  if ($IncludeAlias) { (Import-PowerShellDataFile (Join-Path $repository 'tools/module.psd1')).AliasesToExport }
)
$differences = @(Compare-Object -ReferenceObject @($expected | Sort-Object) -DifferenceObject @($Name | Sort-Object))
if ($differences.Count -gt 0) {
  $details = ($differences | ForEach-Object { "$($_.SideIndicator) $($_.InputObject)" }) -join ', '
  throw "Module exports differ from the declared catalog: $details"
}
