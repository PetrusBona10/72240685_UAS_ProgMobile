using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices.Sensors;

namespace AcademicHybridApp.Services;

public class LocationService : ILocationService
{
    private static readonly TimeSpan _requestTimeout = TimeSpan.FromSeconds(15);

    public async Task<LocationResult> GetCurrentLocationAsync()
    {
        try
        {
            var permission = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (permission != PermissionStatus.Granted)
            {
                permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            }

            if (permission != PermissionStatus.Granted)
            {
                return LocationResult.Failure(
                    LocationErrorType.PermissionDenied,
                    "Izin lokasi belum diberikan. Izinkan akses lokasi saat aplikasi digunakan untuk check-in.");
            }

            if (!Geolocation.Default.IsEnabled)
            {
                return LocationResult.Failure(
                    LocationErrorType.LocationServiceDisabled,
                    "Layanan lokasi perangkat sedang mati. Aktifkan lokasi lalu coba lagi.");
            }

            var request = new GeolocationRequest(GeolocationAccuracy.Best, _requestTimeout);
            var location = await Geolocation.Default.GetLocationAsync(request, CancellationToken.None);
            if (location is null)
            {
                return LocationResult.Failure(
                    LocationErrorType.Timeout,
                    "Lokasi belum berhasil didapatkan. Pastikan Anda berada di area terbuka lalu coba lagi.");
            }

            return LocationResult.FromLocation(
                location.Latitude,
                location.Longitude,
                location.Accuracy,
                location.Timestamp);
        }
        catch (PermissionException)
        {
            return LocationResult.Failure(
                LocationErrorType.PermissionDenied,
                "Akses lokasi ditolak. Buka pengaturan aplikasi dan izinkan lokasi saat aplikasi digunakan.");
        }
        catch (FeatureNotEnabledException)
        {
            return LocationResult.Failure(
                LocationErrorType.LocationServiceDisabled,
                "Layanan lokasi perangkat sedang mati. Aktifkan lokasi lalu coba lagi.");
        }
        catch (FeatureNotSupportedException)
        {
            return LocationResult.Failure(
                LocationErrorType.NotSupported,
                "Perangkat ini tidak mendukung pengambilan lokasi.");
        }
        catch (OperationCanceledException)
        {
            return LocationResult.Failure(
                LocationErrorType.Timeout,
                "Waktu pengambilan lokasi habis. Pastikan sinyal lokasi tersedia lalu coba lagi.");
        }
        catch (TimeoutException)
        {
            return LocationResult.Failure(
                LocationErrorType.Timeout,
                "Waktu pengambilan lokasi habis. Pastikan sinyal lokasi tersedia lalu coba lagi.");
        }
        catch (Exception)
        {
            return LocationResult.Failure(
                LocationErrorType.Unknown,
                "Lokasi tidak dapat diambil saat ini. Periksa pengaturan perangkat lalu coba lagi.");
        }
    }
}
