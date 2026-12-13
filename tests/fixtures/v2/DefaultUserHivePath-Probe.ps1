#Requires -Version 5.1
param (
  [Parameter(Mandatory = $true)]
  [string]
  $ModulePath
)

$ErrorActionPreference = 'Stop'
Import-Module -Name $ModulePath -Force
Set-Location -LiteralPath $env:SystemRoot
Mount-DefaultUserHive -MountName WinkitDefaultPathProbe -WhatIf
