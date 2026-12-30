using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace AshLan
{
    // A V8 isolate and ash_run's reusable UTF-8 buffer must have one owner.
    // Only this thread touches the VM, from construction through destruction.
    // Unity assets and object presentation stay on the caller's thread.
    internal sealed class MatchThread : IDisposable
    {
        readonly BlockingCollection<Action> work = new BlockingCollection<Action>();
        readonly Thread owner;

        public MatchThread()
        {
            // Keep enough native stack for the embedded V8 isolate on ARM64.
            owner = new Thread(Loop,4*1024*1024) { IsBackground = true, Name = "AshLAN match" };
            owner.Start();
        }

        public bool IsOwner => Thread.CurrentThread == owner;

        void Loop()
        {
            foreach (var action in work.GetConsumingEnumerable()) action();
        }

        public Task<T> Submit<T>(Func<T> operation)
        {
            var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            work.Add(() =>
            {
                try { result.SetResult(operation()); }
                catch (Exception e) { result.SetException(e); }
            });
            return result.Task;
        }

        // Menu requests and shutdown are synchronous. Recursive calls from the
        // simulation itself must never queue work behind the current request.
        public T Invoke<T>(Func<T> operation) =>
            IsOwner ? operation() : Submit(operation).GetAwaiter().GetResult();

        public void Dispose()
        {
            work.CompleteAdding();
            owner.Join();
            work.Dispose();
        }
    }
}
