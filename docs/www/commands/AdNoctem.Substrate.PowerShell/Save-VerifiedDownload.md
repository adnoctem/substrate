---
document type: cmdlet
external help file: AdNoctem.Substrate.PowerShell-help.xml
HelpUri: ""
Locale: en-US
Module Name: AdNoctem.Substrate.PowerShell
PlatyPS schema version: 2024-05-01
title: Save-VerifiedDownload
---

# Save-VerifiedDownload

## SYNOPSIS

Downloads HTTPS content and publishes it only after verifying a trusted SHA-256 digest.

## SYNTAX

### __AllParameterSets

```
Save-VerifiedDownload [-Uri] <uri> [-DestinationPath] <string> -TrustedSha256 <string>
 -MaximumBytes <long> [-TimeoutSeconds <int>] [-Overwrite] [-PassThru] [-HttpClient <HttpClient>]
 [-CancellationToken <CancellationToken>] [-WhatIf] [-Confirm] [<CommonParameters>]
```

## ALIASES

None.

## DESCRIPTION

Wraps VerifiedDownloadService with PowerShell path resolution, ShouldProcess, pipeline cancellation and explicit client ownership. TrustedSha256 must come from an independently trusted source; downloading a checksum alongside arbitrary content does not establish trust. The filesystem parent directory must already exist. Existing destinations are rejected unless Overwrite is supplied. Content is streamed to a temporary file in the destination directory, bounded by MaximumBytes and TimeoutSeconds, verified, flushed and then published in one filesystem operation. Cancellation, size violations, transport failures and hash mismatches preserve an existing destination and clean up the temporary file. Publication cannot be interrupted once it starts. WhatIf or declined confirmation performs no download and returns no artifact. Failures are terminating; with PassThru, a FileInfo is returned only after successful verification and publication. File existence alone is not evidence that this invocation succeeded. This command does not execute or extract the file, validate publisher signatures, fetch trusted hashes, choose product versions or retry failed downloads.

## EXAMPLES

### Example 1

```powershell
# Obtain $trustedSha256 from independently authenticated release metadata.
$file = Save-VerifiedDownload -Uri 'https://downloads.example.invalid/tool.zip' `
  -DestinationPath 'C:\Staging\tool.zip' -TrustedSha256 $trustedSha256 `
  -MaximumBytes 104857600 -TimeoutSeconds 300 -PassThru
$file.FullName
```

Create C:\Staging first and supply the trusted 64-character hexadecimal digest. Use the returned artifact only after the call succeeds; do not fall back to an old file after an error.

## PARAMETERS

### -CancellationToken

Optional caller cancellation token combined with PowerShell pipeline cancellation and the timeout. Cancellation produces a terminating error and does not publish partially downloaded content.

```yaml
Type: System.Threading.CancellationToken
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

### -Confirm

Request confirmation before downloading and publishing content.

```yaml
Type: System.Management.Automation.SwitchParameter
DefaultValue: ""
SupportsWildcards: false
Aliases:
  - cf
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

### -DestinationPath

Literal filesystem destination, resolved using the current PowerShell location and provider. The parent must exist; wildcard expansion is not performed. Other providers are rejected.

```yaml
Type: System.String
DefaultValue: ""
SupportsWildcards: false
Aliases: []
ParameterSets:
  - Name: (All)
    Position: 1
    IsRequired: true
    ValueFromPipeline: false
    ValueFromPipelineByPropertyName: false
    ValueFromRemainingArguments: false
DontShow: false
AcceptedValues: []
HelpMessage: ""
```

### -HttpClient

Optional borrowed System.Net.Http.HttpClient. The caller owns its handler, proxy, credentials and disposal, and must keep certificate validation enabled. The command never disposes or reconfigures a borrowed client; it creates and disposes its own default client when omitted.

```yaml
Type: System.Net.Http.HttpClient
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

### -MaximumBytes

Positive maximum payload size in bytes, checked against both the declared and streamed size.

```yaml
Type: System.Int64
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

### -Overwrite

Allow verified content to replace an existing destination. On failure the original destination is retained.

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

### -PassThru

Return System.IO.FileInfo only after successful verification and publication. Default success-stream output is empty.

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

### -TimeoutSeconds

Overall timeout for response headers and body, default 300 seconds; valid range 1 through 2147483. A borrowed client may impose a shorter timeout.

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

### -TrustedSha256

Mandatory independently trusted SHA-256 digest, exactly 64 hexadecimal characters. There is no unverified fallback.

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

### -Uri

Absolute HTTPS source URI without embedded credentials. Certificate validation remains enabled. The service also rejects a final redirect URI that is insecure or contains credentials.

```yaml
Type: System.Uri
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

### -WhatIf

Describe the operation without downloading or writing content.

```yaml
Type: System.Management.Automation.SwitchParameter
DefaultValue: ""
SupportsWildcards: false
Aliases:
  - wi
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

### System.IO.FileInfo

## NOTES

## RELATED LINKS
