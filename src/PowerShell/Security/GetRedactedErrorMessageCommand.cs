using System;
using System.Management.Automation;
using System.Security;
using AdNoctem.Substrate.Security;

namespace AdNoctem.Substrate.PowerShell.Security;

/// <summary>Returns just the exception message with supplied literal secrets removed.</summary>
[Cmdlet(VerbsCommon.Get, "RedactedErrorMessage")]
[OutputType(typeof(string))]
public sealed class GetRedactedErrorMessageCommand : PSCmdlet
{
    [Parameter(Mandatory = true, Position = 0, ValueFromPipeline = true), ValidateNotNull]
    public ErrorRecord ErrorRecord { get; set; } = null!;

    [Parameter(Mandatory = true), AllowEmptyCollection]
    public SecureString[] Secret { get; set; } = Array.Empty<SecureString>();

    protected override void ProcessRecord()
    {
        var message = ErrorRecord.Exception?.Message;
        WriteObject(
            message == null || message.Length == 0
                ? "Unknown error (no message available)."
                : MessageRedactor.Redact(message, Secret)
        );
    }
}
