using System;
using System.Threading;

namespace MasterOfSkipping;

public sealed class SimulationStopRequest : IDisposable
{
    private readonly CancellationTokenSource _source =
        new CancellationTokenSource();

    public CancellationToken Token => _source.Token;

    public bool IsRequested => _source.IsCancellationRequested;

    public void RequestStop()
    {
        _source.Cancel();
    }

    public void Dispose()
    {
        _source.Dispose();
    }
}