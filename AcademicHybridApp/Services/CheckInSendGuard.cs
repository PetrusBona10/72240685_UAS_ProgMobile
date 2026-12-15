using System.Collections.Concurrent;

namespace AcademicHybridApp.Services;

public sealed class CheckInSendGuard
{
    private readonly ConcurrentDictionary<(int MahasiswaId, int KonsultasiId), byte> _active = new();

    public IDisposable? TryAcquire(int mahasiswaId, int konsultasiId)
    {
        var key = (mahasiswaId, konsultasiId);
        return _active.TryAdd(key, 0) ? new Lease(_active, key) : null;
    }

    private sealed class Lease(ConcurrentDictionary<(int MahasiswaId, int KonsultasiId), byte> active, (int MahasiswaId, int KonsultasiId) key) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                active.TryRemove(key, out _);
            }
        }
    }
}
