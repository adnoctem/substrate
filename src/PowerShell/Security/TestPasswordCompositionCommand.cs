using System.Management.Automation;
using System.Security;
using AdNoctem.Substrate.Security;

namespace AdNoctem.Substrate.PowerShell.Security;

[Cmdlet(VerbsDiagnostic.Test, "PasswordComposition")]
[OutputType(typeof(bool))]
public sealed class TestPasswordCompositionCommand : PSCmdlet
{
    [Parameter(Mandatory = true), ValidateNotNull]
    public SecureString Password { get; set; } = null!;

    [Parameter(Mandatory = true), ValidateRange(1, int.MaxValue)]
    public int MinimumLength { get; set; }

    [Parameter(Mandatory = true), ValidateRange(1, 4)]
    public int MinimumClasses { get; set; }

    protected override void ProcessRecord() =>
        WriteObject(PasswordComposition.MeetsRequirements(Password, MinimumLength, MinimumClasses));
}
