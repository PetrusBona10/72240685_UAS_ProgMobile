using AcademicHybridApp.Components.Shared;
using AcademicHybridApp.Services;
using AcademicHybridApp.Services.Local;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AcademicHybridApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder.UseMauiApp<App>();

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddScoped<ToastService>();
		builder.Services.AddSingleton<IUserContext, UserContext>();
		builder.Services.AddSingleton<ILocationService, LocationService>();
		builder.Services.AddSingleton<LocalDatabase>();
		builder.Services.AddSingleton<CheckInSendGuard>();
		builder.Services.AddScoped<IOfflineDataService, OfflineDataService>();
		builder.Services.AddScoped<ISyncService, SyncService>();
		builder.Services.AddHttpClient("ConnectivityHealth", client =>
		{
			client.BaseAddress = new Uri(ApiConfig.BaseAddress);
			client.Timeout = TimeSpan.FromSeconds(3);
		});
		builder.Services.AddSingleton<IConnectivityService, ConnectivityService>();

		builder.Services.AddHttpClient<IDosenService, DosenService>(client =>
		{
			client.BaseAddress = new Uri(ApiConfig.BaseAddress);
			client.Timeout = TimeSpan.FromSeconds(10);
		});

		builder.Services.AddHttpClient<IMahasiswaService, MahasiswaService>(client =>
		{
			client.BaseAddress = new Uri(ApiConfig.BaseAddress);
			client.Timeout = TimeSpan.FromSeconds(10);
		});

		builder.Services.AddHttpClient<IJadwalKonsultasiService, JadwalKonsultasiService>(client =>
		{
			client.BaseAddress = new Uri(ApiConfig.BaseAddress);
			client.Timeout = TimeSpan.FromSeconds(10);
		});

		builder.Services.AddHttpClient<IKonsultasiService, KonsultasiService>(client =>
		{
			client.BaseAddress = new Uri(ApiConfig.BaseAddress);
			client.Timeout = TimeSpan.FromSeconds(10);
		});

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
