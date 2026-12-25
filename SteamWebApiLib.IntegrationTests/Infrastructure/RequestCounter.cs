using System;
using System.Diagnostics.Tracing;
using System.Threading;

namespace SteamWebApiLib.IntegrationTests.Infrastructure;

/// <summary>
/// Counts the HTTP requests of the process, including repeated ones, without a change of the client.
/// </summary>
internal sealed class RequestCounter : EventListener
{
    private Int32 _count;

    public Int32 Count => Volatile.Read(ref _count);

    public RequestCounter()
    {
    }

    protected override void OnEventSourceCreated(EventSource eventSource)
    {
        if (eventSource.Name == "System.Net.Http")
        {
            EnableEvents(eventSource, EventLevel.Informational);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs eventData)
    {
        if (eventData.EventName == "RequestStart") Interlocked.Increment(ref _count);
    }
}
