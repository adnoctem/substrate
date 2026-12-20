---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Test-PasswordComposition
---

# Test-PasswordComposition

## SYNOPSIS

Checks a secure string against caller-selected length and character class requirements.

## SYNTAX

### __AllParameterSets

```
Test-PasswordComposition -Password <securestring> -MinimumLength <int> -MinimumClasses <int>
 [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Counts UTF-16 code units and four character classes. ASCII lowercase letters, ASCII uppercase letters and ASCII digits each form one class. Every other character belongs to the fourth class, including whitespace and non-ASCII letters. This preliminary check returns a Boolean. Account-specific rules, history and domain password filters are evaluated separately by the destination.

## EXAMPLES

### Example 1

```powershell
$secret = Read-Host -AsSecureString -Prompt "Recovery password"
Test-PasswordComposition -Password $secret -MinimumLength 8 -MinimumClasses 3
```

Check the recovery password before provisioning.

## PARAMETERS

### -MinimumClasses

Required number of different classes, from one to four.

```yaml
Type: System.Int32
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

### -MinimumLength

Required number of UTF-16 code units, at least one.

```yaml
Type: System.Int32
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

### -Password

Secure string to inspect. The caller retains ownership.

```yaml
Type: System.Security.SecureString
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

## OUTPUTS

### System.Boolean

## NOTES

## RELATED LINKS
