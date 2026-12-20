---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Get-RedactedErrorMessage
---

# Get-RedactedErrorMessage

## SYNOPSIS

Returns the exception message with supplied secrets masked.

## SYNTAX

### __AllParameterSets

```
Get-RedactedErrorMessage [-ErrorRecord] <ErrorRecord> -Secret <securestring[]> [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Replaces each literal, case-sensitive match of a supplied SecureString with the literal marker `<redacted>`. Overlapping matches are masked together. Empty secure strings are ignored. Omit null entries from the collection. If the exception has no message the command returns a generic description. The original error record is unchanged. Only the returned text is filtered. Encoded, transformed or unknown secrets can still appear in the message.

## EXAMPLES

### Example 1

```powershell
try {
  Get-Item -LiteralPath $path -ErrorAction Stop
}
catch {
  Get-RedactedErrorMessage -ErrorRecord $_ -Secret $credential.Password
}
```

Only log the returned message. The original exception and other error streams can still contain sensitive information.

## PARAMETERS

### -ErrorRecord

The caught PowerShell error record. Accepts pipeline input.

```yaml
Type: System.Management.Automation.ErrorRecord
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: 0
    IsRequired: true
    ValueFromPipeline: true
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -Secret

Secure strings to mask. Pass the Password properties of credentials or secure input collected by the caller.

```yaml
Type: System.Security.SecureString[]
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

### System.Management.Automation.ErrorRecord

## OUTPUTS

### System.String

## NOTES

## RELATED LINKS
