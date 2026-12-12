using System;
using System.IO;
using System.Management.Automation;
using System.Net.Http;
using System.Threading;
using AdNoctem.Substrate.IO;
using AdNoctem.Substrate.Networking;

namespace AdNoctem.Substrate.PowerShell.Networking;

/// <summary>Publishes a download only after verifying an independently trusted SHA-256 digest.</summary>
[Cmdlet(VerbsData.Save, "VerifiedDownload", SupportsShouldProcess = true)]
[OutputType(typeof(FileInfo))]
public sealed class SaveVerifiedDownloadCommand : PSCmdlet, IDisposable
{
    private readonly CancellationTokenSource stopping = new CancellationTokenSource();

    [Parameter(Mandatory = true, Position = 0), ValidateNotNull]
    public Uri Uri { get; set; } = null!;

    [Parameter(Mandatory = true, Position = 1), ValidateNotNullOrEmpty]
    public string DestinationPath { get; set; } = "";

    [Parameter(Mandatory = true), ValidatePattern("^[0-9a-fA-F]{64}$")]
    public string TrustedSha256 { get; set; } = "";

    [Parameter(Mandatory = true), ValidateRange(1L, long.MaxValue)]
    public long MaximumBytes { get; set; }

    [Parameter, ValidateRange(1, 2147483)]
    public int TimeoutSeconds { get; set; } = 300;

    [Parameter]
    public SwitchParameter Overwrite { get; set; }

    [Parameter]
    public SwitchParameter PassThru { get; set; }

    /// <summary>An optional borrowed client. The caller owns its handler, proxy, credentials and disposal.</summary>
    /// <remarks>Certificate validation must remain enabled. The client's own timeout may be shorter than TimeoutSeconds.</remarks>
    [Parameter, ValidateNotNull]
    public HttpClient? HttpClient { get; set; }

    [Parameter]
    public CancellationToken CancellationToken { get; set; }

    protected override void ProcessRecord()
    {
        HttpClient? ownedClient = null;
        try
        {
            if (
                !Uri.IsAbsoluteUri
                || Uri.Scheme != System.Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(Uri.UserInfo)
            )
                throw new ArgumentException(
                    "An absolute HTTPS URI without embedded credentials is required.",
                    nameof(Uri)
                );

            var path = SessionState.Path.GetUnresolvedProviderPathFromPSPath(
                DestinationPath,
                out ProviderInfo provider,
                out _
            );
            if (provider.Name != "FileSystem")
                throw new ArgumentException(
                    "DestinationPath must identify a filesystem file.",
                    nameof(DestinationPath)
                );

            var destination = FileSystemPath.Parse(path);
            if (
                !ShouldProcess(
                    path,
                    Overwrite
                        ? "Download, verify SHA-256 and replace file"
                        : "Download and verify SHA-256"
                )
            )
                return;

            var client = HttpClient;
            if (client == null)
            {
                ownedClient = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
                client = ownedClient;
            }

            using (
                var linked = CancellationTokenSource.CreateLinkedTokenSource(
                    stopping.Token,
                    CancellationToken
                )
            )
                new VerifiedDownloadService(client)
                    .DownloadAsync(
                        Uri,
                        destination,
                        TrustedSha256,
                        MaximumBytes,
                        TimeSpan.FromSeconds(TimeoutSeconds),
                        Overwrite,
                        linked.Token
                    )
                    .GetAwaiter()
                    .GetResult();

            if (PassThru)
                WriteObject(new FileInfo(destination.Value));
        }
        catch (PipelineStoppedException)
        {
            throw;
        }
        catch (Exception error)
        {
            ThrowTerminatingError(
                new ErrorRecord(
                    error,
                    error is OperationCanceledException
                        ? "VerifiedDownloadCancelled"
                        : "VerifiedDownloadFailed",
                    error is OperationCanceledException
                        ? ErrorCategory.OperationStopped
                        : ErrorCategory.InvalidOperation,
                    DestinationPath
                )
            );
        }
        finally
        {
            ownedClient?.Dispose();
            Dispose();
        }
    }

    protected override void StopProcessing()
    {
        try
        {
            stopping.Cancel();
        }
        catch (ObjectDisposedException) { }
    }

    public void Dispose() => stopping.Dispose();
}
