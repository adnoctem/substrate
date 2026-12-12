using System;
using System.Collections;
using System.Collections.Generic;
using System.Management.Automation;
using AdNoctem.Substrate.PowerShell.Infrastructure;

namespace AdNoctem.Substrate.PowerShell.Registry;

/// <summary>Adapts an observed registry CRUD status or an explicit caller outcome without rereading the registry.</summary>
[Cmdlet(VerbsData.ConvertTo, "RegistryOperationResult", DefaultParameterSetName = "Operation")]
[OutputType(typeof(PSObject))]
public sealed class ConvertToRegistryOperationResultCommand : PSCmdlet
{
    [
        Parameter(
            Mandatory = true,
            Position = 0,
            ValueFromPipeline = true,
            ParameterSetName = "Operation"
        ),
        AllowNull
    ]
    public PSObject? InputObject { get; set; }

    [Parameter(Mandatory = true), ValidateNotNullOrEmpty]
    public string Target { get; set; } = "";

    [Parameter(Mandatory = true), ValidateNotNullOrEmpty]
    public string Action { get; set; } = "";

    [Parameter]
    public string Source { get; set; } = "Registry";

    [Parameter]
    public string? Scope { get; set; }

    [Parameter]
    public string? Detail { get; set; }

    [Parameter(Mandatory = true, ParameterSetName = "Skipped")]
    public SwitchParameter Skipped { get; set; }

    [Parameter(Mandatory = true, ParameterSetName = "Skipped"), ValidateNotNullOrEmpty]
    public string SkippedReason { get; set; } = "";

    [Parameter(Mandatory = true, ParameterSetName = "Failed"), ValidateNotNullOrEmpty]
    public string ErrorMessage { get; set; } = "";

    protected override void ProcessRecord()
    {
        var fields = new Dictionary<string, object?>();
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Scope)))
            fields["Scope"] = Scope;
        if (MyInvocation.BoundParameters.ContainsKey(nameof(Detail)))
            fields["Detail"] = Detail;

        string status;
        if (ParameterSetName == "Skipped")
        {
            if (!Skipped)
            {
                Invalid("Skipped must be true when supplying SkippedReason.");
                return;
            }
            status = "Skipped";
            fields["SkippedReason"] = SkippedReason;
            fields["Changed"] = false;
        }
        else if (ParameterSetName == "Failed")
        {
            status = "Failed";
            fields["ErrorMessage"] = ErrorMessage;
            // A failed operation may have partially changed several registry paths.
        }
        else
        {
            var raw = ReadStatus();
            switch (raw)
            {
                case "Created":
                case "Updated":
                case "Removed":
                    fields["Changed"] = true;
                    fields["AlreadyCompliant"] = false;
                    break;
                case "Unchanged":
                case "AlreadyExists":
                case "NotFound":
                case "KeyNotFound":
                    fields["Changed"] = false;
                    fields["AlreadyCompliant"] = true;
                    break;
                default:
                    Invalid(
                        "Supply a registry CRUD result with a known Status, or use -Skipped -SkippedReason or -ErrorMessage for an explicit outcome. A missing result does not prove failure or a skipped operation."
                    );
                    return;
            }
            status = raw!;
        }
        WriteObject(OperationOutput.Create(Target, Source, Action, status, fields));
    }

    private string? ReadStatus()
    {
        if (InputObject?.BaseObject is IDictionary dictionary)
        {
            foreach (DictionaryEntry entry in dictionary)
                if (
                    string.Equals(entry.Key as string, "Status", StringComparison.OrdinalIgnoreCase)
                )
                    return entry.Value as string;
            return null;
        }
        return InputObject?.Properties["Status"]?.Value as string;
    }

    private void Invalid(string message) =>
        ThrowTerminatingError(
            new ErrorRecord(
                new ArgumentException(message),
                "InvalidRegistryOperationOutcome",
                ErrorCategory.InvalidArgument,
                InputObject
            )
        );
}
