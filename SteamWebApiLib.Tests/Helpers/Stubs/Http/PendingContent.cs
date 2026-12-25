using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SteamWebApiLib.Tests.Helpers.Stubs.Http
{
    /// <summary>
    /// Sends the body after <see cref="Release"/>. A canceled read fails like a closed connection.
    /// </summary>
    internal sealed class PendingContent(String body) : HttpContent
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Boolean ThrowOnCancel { get; init; }

        public void Release()
        {
            _released.SetResult();
        }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            return SerializeToStreamAsync(stream, context, CancellationToken.None);
        }

        protected override async Task SerializeToStreamAsync(
            Stream stream,
            TransportContext? context,
            CancellationToken cancellationToken
        )
        {
            using (cancellationToken.Register(Close))
            {
                await _released.Task.ConfigureAwait(false);
            }

            await stream.WriteAsync(Encoding.UTF8.GetBytes(body), cancellationToken).ConfigureAwait(false);
        }

        private void Close()
        {
            _released.TrySetException(new IOException("The connection was closed."));
            if (ThrowOnCancel) throw new InvalidOperationException("The cancellation callback failed.");
        }

        protected override Boolean TryComputeLength(out Int64 length)
        {
            length = 0;
            return false;
        }
    }
}
