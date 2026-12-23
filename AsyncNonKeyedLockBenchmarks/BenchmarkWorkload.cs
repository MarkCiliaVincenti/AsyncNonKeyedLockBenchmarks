using DeterministicGuids;
using System.Runtime.CompilerServices;

namespace AsyncNonKeyedLockBenchmarks
{
    internal sealed class BenchmarkWorkload
    {
        private readonly int _operationsPerWorker;
        private readonly ValueTask[] _workers;
        private readonly Func<int, Task, ValueTask> _runWorker;
        private readonly int _guidReversals;

        public BenchmarkWorkload((int OperationsPerWorker, int Contention) setting, int guidReversals,
            Func<int, Task, ValueTask> runWorker)
        {
            _guidReversals = guidReversals;
            _operationsPerWorker = setting.OperationsPerWorker;
            _runWorker = runWorker;
            _workers = new ValueTask[setting.Contention];
        }

        public void Operation()
        {
            for (int i = 0; i < _guidReversals; i++)
            {
                var guid = DeterministicGuid.Create(DeterministicGuid.Namespaces.Events, i.ToString());
                var reversed = new string(guid.ToString().Reverse().ToArray());
                GC.KeepAlive(reversed);
            }
        }

        public ValueTask Run()
        {
            if (_workers.Length == 1)
            {
                return _runWorker(_operationsPerWorker, Task.CompletedTask);
            }

            var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            for (int i = 0; i < _workers.Length; i++)
            {
                _workers[i] = _runWorker(_operationsPerWorker, start.Task);
            }

            // Every worker has attempted its first acquisition. Let the first holder proceed.
            start.SetResult();
            return WaitForWorkersAsync();
        }

        [AsyncMethodBuilder(typeof(PoolingAsyncValueTaskMethodBuilder))]
        private async ValueTask WaitForWorkersAsync()
        {
            // All workers are already running. Consume each ValueTask once, even on failure.
            List<Exception>? failures = null;
            for (int i = 0; i < _workers.Length; i++)
            {
                try
                {
                    await _workers[i].ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    (failures ??= []).Add(ex);
                }
                _workers[i] = default;
            }

            if (failures is not null)
            {
                throw new AggregateException(failures);
            }
        }
    }
}
