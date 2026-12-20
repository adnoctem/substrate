#Requires -Version 5.1
#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

Describe 'Provisioning checks' {
  BeforeAll {
    $root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
    . (Join-Path $root 'tools/probe.ps1')
    $script:module = Join-Path $root 'build/module/AdNoctem.Substrate.PowerShell/AdNoctem.Substrate.PowerShell.psd1'
  }

  It 'checks composition and masks supplied secrets in <Engine>' -ForEach @(@{ Engine = 'powershell.exe' }, @{ Engine = 'pwsh' }) {
    $probe = Join-Path $root 'tests/fixtures/v2/Provisioning-Probe.ps1'
    $result = Invoke-SubstrateHostProbe -Engine $Engine -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $probe, '-ModulePath', $script:module)
    $result.ExitCode | Should -Be 0 -Because $result.Output
  }

  It 'borrows a module-free Windows session and fails closed on probe or transport errors' {
    Import-Module $script:module
    $session = New-PSSession -UseWindowsPowerShell
    try {
      $simulatePending = {
        if (Get-Module AdNoctem.Substrate.PowerShell) { throw 'Unexpected target dependency.' }
        function global:Get-ItemPropertyValue { 'TestMachine' }
        function global:Get-ItemProperty {
          [pscustomobject]@{
            PendingFileRenameOperations  = @('source', '')
            PendingFileRenameOperations2 = @('')
          }
        }
        function global:Test-Path {
          param ([string]$LiteralPath)
          $LiteralPath -like '*\RebootRequired'
        }
        function global:Invoke-CimMethod { [pscustomobject]@{ ReturnValue = 0; RebootPending = $false; IsHardRebootPending = $true } }
        function global:Get-CimInstance { [pscustomobject]@{ Name = 'TestMachine' } }
      }
      Invoke-Command -Session $session -ScriptBlock $simulatePending
      $status = Test-PendingReboot -Session $session -ErrorAction Stop
      $status.PendingReboot | Should -BeTrue
      $status.Indicators | Should -Be @('PendingFileRenameOperations', 'WindowsUpdate', 'SCCMClient')
      Invoke-Command -Session $session -ScriptBlock {
        function global:Get-ItemProperty { [pscustomobject]@{} }
        function global:Test-Path { $false }
        function global:Invoke-CimMethod { [pscustomobject]@{ ReturnValue = 0; RebootPending = $false; IsHardRebootPending = $false } }
      }
      $clear = Test-PendingReboot -Session $session -ErrorAction Stop
      $clear.PendingReboot | Should -BeFalse
      $clear.Indicators.Count | Should -Be 0
      Invoke-Command -Session $session -ScriptBlock {
        function global:Get-ItemProperty { throw 'Unreadable session manager.' }
      }
      { Test-PendingReboot -Session $session -ErrorAction Stop } | Should -Throw '*Unreadable session manager*'
    }
    finally {
      Remove-PSSession -Session $session
    }
    { Test-PendingReboot -Session $session -ErrorAction Stop } | Should -Throw
    { Test-PendingReboot -Session $null -ErrorAction Stop } | Should -Throw
  }
}
