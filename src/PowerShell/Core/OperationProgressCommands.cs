using System;
using System.Diagnostics;
using System.Management.Automation;

namespace AdNoctem.Substrate.PowerShell.Core;

/// <summary>Progress state owned by one PowerShell operation on its pipeline thread.</summary>
/// <remarks>Create a separate context for each operation. IDs are chosen by the caller and must not collide with other active progress.
/// Completion is final; it is never throttled. The context owns no native resources and is not thread-safe.</remarks>
public sealed class OperationProgressContext
{
    private readonly Stopwatch timer = new Stopwatch();
    public string Activity { get; }
    public int Id { get; }
    public int ParentId { get; }
    public int IntervalMilliseconds { get; }
    public bool IsCompleted { get; private set; }

    internal OperationProgressContext(
        string activity,
        int id,
        int parentId,
        int intervalMilliseconds
    )
    {
        Activity = activity;
        Id = id;
        ParentId = parentId;
        IntervalMilliseconds = intervalMilliseconds;
    }

    internal ProgressRecord? CreateRecord(
        string status,
        string? currentOperation,
        long current,
        long total,
        bool force,
        bool completed
    )
    {
        if (IsCompleted)
        {
            if (completed)
                return null;
            throw new InvalidOperationException(
                "This progress context is complete. Create a new context for another operation."
            );
        }

        if (
            !completed
            && !force
            && timer.IsRunning
            && timer.ElapsedMilliseconds < IntervalMilliseconds
        )
            return null;

        var record = new ProgressRecord(Id, Activity, status)
        {
            ParentActivityId = ParentId,
            CurrentOperation = currentOperation,
            PercentComplete = total <= 0 ? -1 : (int)Math.Min(100.0, 100.0 * current / total),
            RecordType = completed ? ProgressRecordType.Completed : ProgressRecordType.Processing,
        };
        timer.Restart();
        IsCompleted = completed;
        return record;
    }
}

[Cmdlet(VerbsCommon.New, "OperationProgress")]
[OutputType(typeof(OperationProgressContext))]
public sealed class NewOperationProgressCommand : PSCmdlet
{
    [Parameter(Mandatory = true, Position = 0), ValidateNotNullOrEmpty]
    public string Activity { get; set; } = "";

    [Parameter, ValidateRange(0, int.MaxValue)]
    public int Id { get; set; }

    [Parameter, ValidateRange(-1, int.MaxValue)]
    public int ParentId { get; set; } = -1;

    [Parameter, ValidateRange(0, int.MaxValue)]
    public int IntervalMilliseconds { get; set; } = 250;

    protected override void ProcessRecord()
    {
        if (Id == ParentId)
        {
            ThrowTerminatingError(
                new ErrorRecord(
                    new ArgumentException("Id and ParentId must differ."),
                    "ProgressParentEqualsId",
                    ErrorCategory.InvalidArgument,
                    Id
                )
            );
            return;
        }
        WriteObject(new OperationProgressContext(Activity, Id, ParentId, IntervalMilliseconds));
    }
}

[Cmdlet(VerbsCommunications.Write, "OperationProgress")]
public sealed class WriteOperationProgressCommand : PSCmdlet
{
    [Parameter(Mandatory = true, Position = 0), ValidateNotNull]
    public OperationProgressContext Context { get; set; } = null!;

    [Parameter, ValidateNotNullOrEmpty]
    public string Status { get; set; } = "Processing";

    [Parameter]
    public string? CurrentOperation { get; set; }

    [Parameter, ValidateRange(0L, long.MaxValue)]
    public long Current { get; set; }

    [Parameter, ValidateRange(0L, long.MaxValue)]
    public long Total { get; set; }

    [Parameter]
    public SwitchParameter Force { get; set; }

    [Parameter]
    public SwitchParameter Completed { get; set; }

    protected override void ProcessRecord()
    {
        var record = Context.CreateRecord(
            Status,
            CurrentOperation,
            Current,
            Total,
            Force,
            Completed
        );
        if (record != null)
            WriteProgress(record);
    }
}
