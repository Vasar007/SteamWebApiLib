using System;
using System.Threading;

namespace SteamWebApiLib.Tests.Helpers
{
    /// <summary>
    /// Stands for the context of a UI thread and counts the work that a call sends back to that thread.
    /// </summary>
    internal sealed class UiContext : SynchronizationContext
    {
        private Int32 _callbackCount;

        public Int32 CallbackCount => Volatile.Read(ref _callbackCount);

        public UiContext()
        {
        }

        public T Start<T>(Func<T> call)
        {
            var previous = Current;
            SetSynchronizationContext(this);
            try
            {
                return call();
            }
            finally
            {
                SetSynchronizationContext(previous);
            }
        }

        public override void Post(SendOrPostCallback callback, Object? state)
        {
            Interlocked.Increment(ref _callbackCount);
            base.Post(callback, state);
        }
    }
}
