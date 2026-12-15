using Microsoft.Extensions.Http;
using Microsoft.Maui.Networking;

namespace AcademicHybridApp.Services;

public sealed class ConnectivityService : IConnectivityService, IDisposable
{
    private const string HealthClientName = "ConnectivityHealth";
    private readonly HttpClient _healthClient;
    private bool _isOnline;
    private bool _disposed;

    public ConnectivityService(IHttpClientFactory httpClientFactory)
    {
        _healthClient = httpClientFactory.CreateClient(HealthClientName);
        Connectivity.Current.ConnectivityChanged += OnConnectivityChanged;
    }

    public bool IsOnline => _isOnline;

    public event EventHandler? Changed;

    public async Task<bool> CheckAsync()
    {
        if (!HasInternetAccess())
        {
            SetOnline(false);
            return false;
        }

        try
        {
            using var response = await _healthClient.GetAsync("health");
            SetOnline(response.IsSuccessStatusCode);
        }
        catch (OperationCanceledException)
        {
            SetOnline(false);
        }
        catch (HttpRequestException)
        {
            SetOnline(false);
        }
        catch (Exception)
        {
            SetOnline(false);
        }

        return IsOnline;
    }

    public void ReportApiResponse(bool responseReceived)
    {
        SetOnline(responseReceived && HasInternetAccess());
    }

    private static bool HasInternetAccess()
    {
        try
        {
            return Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs eventArgs)
    {
        _ = CheckAsync();
    }

    private void SetOnline(bool online)
    {
        if (_isOnline == online)
        {
            return;
        }

        _isOnline = online;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Connectivity.Current.ConnectivityChanged -= OnConnectivityChanged;
        _disposed = true;
    }
}
