#Requires -Version 5.1
#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

Describe 'C# Office assessment compatibility' {
  BeforeAll { . (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'tools/probe.ps1') }

  It 'reopens the supplied journal root for preview and confirmation of <Command> in <Engine>' -ForEach @(
    foreach ($engine in 'powershell.exe', 'pwsh') {
      foreach ($command in 'Resume-OfficeInstallation', 'Resume-OfficeMigration') {
        @{ Engine = $engine; Command = $command }
      }
    }
  ) {
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $module = Join-Path $root 'build/module/AdNoctem.Substrate.PowerShell/AdNoctem.Substrate.PowerShell.psd1'
    $probe = Join-Path $root 'tests/fixtures/v2/Office-Resume-Probe.ps1'
    $result = Invoke-SubstrateHostProbe -Engine $Engine -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $probe, '-ModulePath', $module, '-Command', $Command)
    $result.ExitCode | Should -Be 0 -Because $result.Output
  }

  It 'preserves target and evidence reports in <Engine>' -ForEach @(@{ Engine = 'powershell.exe' }, @{ Engine = 'pwsh' }) {
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $reports = Join-Path $root 'build/test-results/office'
    $null = [IO.Directory]::CreateDirectory($reports)

    foreach ($implementation in @('v1', 'v2')) {
      $module = if ($implementation -eq 'v1') { Join-Path $root 'build/baseline/d2d1498275806684b44169504146302d54b7a084/src/PSFoundation.psd1' } else { Join-Path $root 'build/module/AdNoctem.Substrate.PowerShell/AdNoctem.Substrate.PowerShell.psd1' }

      $result = Invoke-SubstrateHostProbe -Engine $Engine -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $root 'tests/fixtures/v2/Office-Probe.ps1'), '-ModulePath', $module, '-ReportPath', (Join-Path $reports "$Engine-$implementation.json"))
      $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    $before = Get-Content (Join-Path $reports "$Engine-v1.json") -Raw | ConvertFrom-Json
    $after = Get-Content (Join-Path $reports "$Engine-v2.json") -Raw | ConvertFrom-Json
    $differences = @()

    foreach ($case in $before.PSObject.Properties) {
      if (($case.Value | ConvertTo-Json -Depth 30 -Compress) -cne ($after.($case.Name) | ConvertTo-Json -Depth 30 -Compress)) { $differences += $case.Name }
    }

    $differences | Should -BeNullOrEmpty -Because "v1/v2 Office differences: $($differences -join ', '); reports: $reports"
  }

  It 'defaults the Office recovery root to winkit-Office in <Engine>' -ForEach @(@{ Engine = 'powershell.exe' }, @{ Engine = 'pwsh' }) {
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    $reports = Join-Path $root 'build/test-results/office'
    $null = [IO.Directory]::CreateDirectory($reports)
    $report = Join-Path $reports "$Engine-default-root.json"
    $module = Join-Path $root 'build/module/AdNoctem.Substrate.PowerShell/AdNoctem.Substrate.PowerShell.psd1'
    $result = Invoke-SubstrateHostProbe -Engine $Engine -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $root 'tests/fixtures/v2/Office-DefaultRoot-Probe.ps1'), '-ModulePath', $module, '-ReportPath', $report)
    $result.ExitCode | Should -Be 0 -Because $result.Output
    $observed = Get-Content $report -Raw | ConvertFrom-Json

    $observed.Message | Should -Match 'winkit-Office'
    $observed.DiagnosticPath | Should -Match '\\winkit-Office$'
  }
}
