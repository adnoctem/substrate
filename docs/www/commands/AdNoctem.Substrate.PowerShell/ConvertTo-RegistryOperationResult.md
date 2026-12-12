---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: ConvertTo-RegistryOperationResult
---

# ConvertTo-RegistryOperationResult

## SYNOPSIS

Converts a registry CRUD result or an explicit caller outcome into an operation result.

## SYNTAX

### Operation (Default)

```
ConvertTo-RegistryOperationResult [-InputObject] <psobject> -Target <string> -Action <string>
 [-Source <string>] [-Scope <string>] [-Detail <string>] [<CommonParameters>]
```

### Skipped

```
ConvertTo-RegistryOperationResult -Target <string> -Action <string> -Skipped -SkippedReason <string>
 [-Source <string>] [-Scope <string>] [-Detail <string>] [<CommonParameters>]
```

### Failed

```
ConvertTo-RegistryOperationResult -Target <string> -Action <string> -ErrorMessage <string>
 [-Source <string>] [-Scope <string>] [-Detail <string>] [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Preserves Created, Updated, Removed, Unchanged, AlreadyExists, NotFound and KeyNotFound statuses from registry CRUD commands without reading or changing the registry. Created/Updated/Removed set Changed true and AlreadyCompliant false; the other known statuses set Changed false and AlreadyCompliant true. These flags describe the observed CRUD result, not a transaction across paths. A missing result is ambiguous because confirmation, WhatIf and errors can all suppress output: pass -Skipped -SkippedReason for a known skipped operation or -ErrorMessage for a caught failure. Null, missing and unknown statuses are rejected rather than guessed. Failed results omit Changed and AlreadyCompliant because partial changes may have occurred. Skipped results set Changed false but do not claim compliance. ConvertTo-RegistrySettingResult remains the separate post-apply desired-state audit.

## EXAMPLES

### Example 1

```powershell
# Convert a result observed from Set-RegistryValue.
$operation | ConvertTo-RegistryOperationResult -Target 'HKCU:\Software\Example\Enabled' -Action SetValue -Scope CurrentUser
# When the caller explicitly skipped the operation:
ConvertTo-RegistryOperationResult -Target 'HKCU:\Software\Example\Enabled' -Action SetValue -Skipped -SkippedReason WhatIf
# In the caller's catch block:
ConvertTo-RegistryOperationResult -Target 'HKCU:\Software\Example\Enabled' -Action SetValue -ErrorMessage $_.Exception.Message
```

Own ShouldProcess in the calling script and record its declined branch explicitly. Do not pass an ambiguous null result as though it proved a skip or failure.

## PARAMETERS

### -Action

Caller-owned operation label, such as SetValue or RemoveKey.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Detail

Optional result detail, emitted only when supplied.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: false
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -ErrorMessage

Nonempty caught failure message; produces Status Failed and the Error field. Does not assert that nothing changed.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: Failed
    Position: Named
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -InputObject

Registry CRUD result with a known Status; accepts pipeline objects and dictionaries. Explicit null is rejected. Required only in the Operation parameter set.

```yaml
Type: System.Management.Automation.PSObject
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: Operation
    Position: 0
    IsRequired: true
    ValueFromPipeline: true
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Scope

Optional caller-owned scope label, emitted only when supplied.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: false
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Skipped

Explicitly records that the caller did not perform the operation. Must be true and requires SkippedReason.

```yaml
Type: System.Management.Automation.SwitchParameter
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: Skipped
    Position: Named
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -SkippedReason

Nonempty reason for an explicit skip, such as WhatIf or Declined.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: Skipped
    Position: Named
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Source

Result source; defaults to Registry.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: false
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Target

Explicit result target, normally the registry path plus value name. Required for every outcome, including skipped and failed operations.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: Named
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### CommonParameters

This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable,
-InformationAction, -InformationVariable, -OutBuffer, -OutVariable, -PipelineVariable,
-ProgressAction, -Verbose, -WarningAction, and -WarningVariable. For more information, see
[about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

### System.Management.Automation.PSObject

## OUTPUTS

### System.Management.Automation.PSObject

## NOTES

## RELATED LINKS
