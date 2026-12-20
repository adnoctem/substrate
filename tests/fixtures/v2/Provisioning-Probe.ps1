#Requires -Version 5.1
param ([Parameter(Mandatory = $true)][string]$ModulePath)

$ErrorActionPreference = 'Stop'
Import-Module $ModulePath
# Windows PowerShell lacks New-PSSession -UseWindowsPowerShell. Wrap a child process
# only in this test so the desktop caller exercises real remoting without WinRM.
if ($PSEdition -eq 'Desktop') {
  $types = [System.Management.Automation.Runspaces.TypeTable]::LoadDefaultTypeFiles()
  $runspace = [RunspaceFactory]::CreateOutOfProcessRunspace($types)
  try {
    $runspace.Open()
    $constructor = [System.Management.Automation.Runspaces.PSSession].GetConstructors('Instance,NonPublic') |
      Where-Object { $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.IsInstanceOfType($runspace) }
    $session = $constructor.Invoke(@($runspace))
    $result = Test-PendingReboot -Session $session -ErrorAction Stop
    if ($result.PendingReboot -isnot [bool] -or $session.State -ne 'Opened') {
      throw 'Session probe did not return a reboot status and preserve the session.'
    }
  }
  finally {
    $runspace.Dispose()
  }
}

$first = [securestring]::new()
$second = [securestring]::new()
try {
  foreach ($ch in 'Abcdef12'.ToCharArray()) { $first.AppendChar($ch) }
  foreach ($ch in '12xyz'.ToCharArray()) { $second.AppendChar($ch) }
  if (-not (Test-PasswordComposition -Password $first -MinimumLength 8 -MinimumClasses 3)) {
    throw 'The exact boundary was rejected.'
  }
  if ((Test-PasswordComposition -Password $first -MinimumLength 9 -MinimumClasses 3) -or
    (Test-PasswordComposition -Password $first -MinimumLength 8 -MinimumClasses 4)) {
    throw 'A composition requirement was ignored.'
  }
  $first.AppendChar('!')
  if (-not (Test-PasswordComposition -Password $first -MinimumLength 9 -MinimumClasses 4)) {
    throw 'The fourth class was ignored.'
  }
  $first.RemoveAt(8)
  try {
    throw 'Synthetic Abcdef12xyz and 12xyz'
  }
  catch {
    $record = $_
  }
  $message = $record | Get-RedactedErrorMessage -Secret @($first, $second)
  if ($message -cne 'Synthetic <redacted> and <redacted>' -or $record.Exception.Message -cne 'Synthetic Abcdef12xyz and 12xyz') {
    throw 'Redaction failed or changed the input record.'
  }
}
finally {
  $first.Dispose()
  $second.Dispose()
}
