---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: New-OperationProgress
---

# New-OperationProgress

## SYNOPSIS

Creates a caller-owned context for throttled PowerShell progress.

## SYNTAX

### __AllParameterSets

```
New-OperationProgress [-Activity] <string> [-Id <int>] [-ParentId <int>]
 [-IntervalMilliseconds <int>] [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Creates an independent progress context without rendering or writing business results. Pass the context to Write-OperationProgress on the same pipeline thread. Choose IDs that do not collide with other active operations and complete children before parents in finally. Progress preferences remain under host control; this helper does not cancel the underlying work.

## EXAMPLES

### Example 1

```powershell
$progress = New-OperationProgress -Activity 'Reading messages' -Id 20
try {
  Write-OperationProgress $progress -Status 'Reading' -Current 1 -Total 10
  Write-OperationProgress $progress -Status 'Writing report' -Force
}
finally {
  Write-OperationProgress $progress -Completed
}
```

Completion in finally also clears the display when the operation fails.

## PARAMETERS

### -Activity

Nonempty activity label retained for the lifetime of the context.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: 0
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Id

Nonnegative progress ID; defaults to 0. Choose distinct IDs for simultaneous operations.

```yaml
Type: System.Int32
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

### -IntervalMilliseconds

Minimum interval between ordinary updates; defaults to 250 milliseconds. Zero disables throttling.

```yaml
Type: System.Int32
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

### -ParentId

Parent progress ID, or -1 for no parent (the default). Must differ from Id.

```yaml
Type: System.Int32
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

### CommonParameters

This cmdlet supports the common parameters: -Debug, -ErrorAction, -ErrorVariable,
-InformationAction, -InformationVariable, -OutBuffer, -OutVariable, -PipelineVariable,
-ProgressAction, -Verbose, -WarningAction, and -WarningVariable. For more information, see
[about_CommonParameters](https://go.microsoft.com/fwlink/?LinkID=113216).

## INPUTS

## OUTPUTS

### AdNoctem.Substrate.PowerShell.Core.OperationProgressContext

## NOTES

## RELATED LINKS
