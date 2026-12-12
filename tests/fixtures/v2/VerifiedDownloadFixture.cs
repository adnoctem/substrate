using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SubstrateDownloadFixture
{
    // Compiled by Add-Type in both PowerShell hosts; keep C# 5 syntax.
    public sealed class Handler : HttpMessageHandler
    {
        public int Calls;
        public bool Disposed;
        public string Mode = "Content";
        public readonly ManualResetEventSlim Reading = new ManualResetEventSlim();
        public static readonly byte[] Payload = Encoding.UTF8.GetBytes(
            "synthetic verified download"
        );
        public static string Digest
        {
            get
            {
                using (var hash = SHA256.Create())
                    return BitConverter.ToString(hash.ComputeHash(Payload)).Replace("-", "");
            }
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Calls++;
            var response = new HttpResponseMessage(HttpStatusCode.OK);
            response.RequestMessage = request;
            response.Content =
                Mode == "Wait"
                    ? (HttpContent)new StreamContent(new WaitingBody(Reading))
                    : new ByteArrayContent(Payload);
            return Task.FromResult(response);
        }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    public sealed class WaitingBody : MemoryStream
    {
        private readonly ManualResetEventSlim reading;

        public WaitingBody(ManualResetEventSlim reading)
        {
            this.reading = reading;
        }

        public override bool CanSeek
        {
            get { return false; }
        }

        public override async Task<int> ReadAsync(
            byte[] buffer,
            int offset,
            int count,
            CancellationToken cancellationToken
        )
        {
            reading.Set();
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return 0;
        }
    }
}
