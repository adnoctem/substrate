---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Write-OperationProgress
---

# Write-OperationProgress

## SYNOPSIS

Renders a throttled progress update or completes an operation.

## SYNTAX

### __AllParameterSets

```
Write-OperationProgress [-Context] <OperationProgressContext> [-Status <string>]
 [-CurrentOperation <string>] [-Current <long>] [-Total <long>] [-Force] [-Completed]
 [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

The first update always renders. Subsequent ordinary updates are suppressed until the context interval elapses. Force bypasses throttling, as does Completed. Total 0 renders indeterminate progress (-1); positive totals produce percentages from 0 to 100, clamped when Current exceeds Total. Completion is final and repeated completion is harmless; other updates after completion fail. The command writes only to the progress stream, observes the host progress preference and does not change success-stream operation results. Use finally to complete progress during errors and cancellation; callers remain responsible for cancellation and partial-completion behavior of their work.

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

### -Completed

Render completion immediately and close this context. Repeated completion emits nothing.

```yaml
Type: System.Management.Automation.SwitchParameter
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

### -Context

Context returned by New-OperationProgress, owned by this operation and used on one pipeline thread.

```yaml
Type: AdNoctem.Substrate.PowerShell.Core.OperationProgressContext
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

### -Current

Nonnegative completed item count, default 0.

```yaml
Type: System.Int64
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

### -CurrentOperation

Optional detail such as the item or folder currently being processed.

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

### -Force

Render immediately even within the throttle interval.

```yaml
Type: System.Management.Automation.SwitchParameter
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

### -Status

Nonempty status text, default Processing. Supply a phase description appropriate to the operation.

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

### -Total

Nonnegative total item count, default 0 for an unknown total.

```yaml
Type: System.Int64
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

### System.Object

## NOTES

## RELATED LINKS
