
using System.Globalization;
using System.Text.Json;
using Azon.DAL.DAL;
using Azon.DAL.Repositories.Interfaces;
using Azon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Azon.API.BackgroundServices;

public sealed class PrayerTimeSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<PrayerTimeSyncBackgroundService> _logger;

    private static readonly TimeZoneInfo UzbekistanTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent");

    public PrayerTimeSyncBackgroundService(
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory,
        ILogger<PrayerTimeSyncBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "Prayer time sync service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SyncPrayerTimesAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Prayer time synchronization failed.");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromHours(6),
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }

        _logger.LogInformation(
            "Prayer time sync service stopped.");
    }

    private async Task SyncPrayerTimesAsync(
        CancellationToken cancellationToken)
    {
        var localDate = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(
                DateTime.UtcNow,
                UzbekistanTimeZone));

        using var scope = _scopeFactory.CreateScope();

        var dbContext =
            scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var repository =
            scope.ServiceProvider.GetRequiredService<IPrayerTimeRepository>();

        var cities = await dbContext.Cities
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var client = _httpClientFactory.CreateClient("AlAdhan");

        foreach (var city in cities)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (city.Latitude <= -90m ||
                city.Latitude >= 90m ||
                city.Longitude < -180m ||
                city.Longitude > 180m)
            {
                _logger.LogWarning(
                    "Invalid coordinates for city {CityId}.",
                    city.Id);

                continue;
            }

            var dates = new[]
            {
                localDate,
                localDate.AddDays(1)
            };

            foreach (var date in dates)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var prayerTime = await FetchPrayerTimeAsync(
                        client,
                        city.Id,
                        (double)city.Latitude,
                        (double)city.Longitude,
                        date,
                        cancellationToken);

                    var existing =
                        await repository.GetByCityAndDateAsync(
                            city.Id,
                            date);

                    if (existing is null)
                    {
                        await repository.CreateAsync(prayerTime);
                    }
                    else
                    {
                        existing.Fajr = prayerTime.Fajr;
                        existing.Sunrise = prayerTime.Sunrise;
                        existing.Dhuhr = prayerTime.Dhuhr;
                        existing.Asr = prayerTime.Asr;
                        existing.Maghrib = prayerTime.Maghrib;
                        existing.Isha = prayerTime.Isha;
                        existing.CalculationMethod =
                            prayerTime.CalculationMethod;
                        existing.Source = prayerTime.Source;

                        await repository.UpdateAsync(existing);
                    }

                    _logger.LogInformation(
                        "Prayer times synchronized. CityId: {CityId}, Date: {Date}",
                        city.Id,
                        date);
                }
                catch (OperationCanceledException)
                    when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to sync prayer times. CityId: {CityId}, Date: {Date}",
                        city.Id,
                        date);
                }
            }
        }
    }

    private static async Task<PrayerTime> FetchPrayerTimeAsync(
        HttpClient client,
        long cityId,
        double latitude,
        double longitude,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        var dateString = date.ToString(
            "dd-MM-yyyy",
            CultureInfo.InvariantCulture);

        var url =
            $"v1/timings/{dateString}" +
            $"?latitude={latitude.ToString(CultureInfo.InvariantCulture)}" +
            $"&longitude={longitude.ToString(CultureInfo.InvariantCulture)}" +
            "&method=3";

        using var response = await client.GetAsync(
            url,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream =
            await response.Content.ReadAsStreamAsync(
                cancellationToken);

        using var document = await JsonDocument.ParseAsync(
            stream,
            cancellationToken: cancellationToken);

        var root = document.RootElement;

        if (!root.TryGetProperty("code", out var code) ||
            code.GetInt32() != 200)
        {
            throw new InvalidOperationException(
                "AlAdhan API returned an unsuccessful response.");
        }

        var timings = root
            .GetProperty("data")
            .GetProperty("timings");

        return new PrayerTime
        {
            CityId = cityId,
            PrayerDate = date,

            Fajr = ParseTime(timings, "Fajr"),
            Sunrise = ParseTime(timings, "Sunrise"),
            Dhuhr = ParseTime(timings, "Dhuhr"), 
            Asr = ParseTime(timings, "Asr"),
            Maghrib = ParseTime(timings, "Maghrib"),
            Isha = ParseTime(timings, "Isha"),

            CalculationMethod = "3 - Muslim World League",
            Source = "AlAdhan API"
        };
    }

    private static TimeOnly ParseTime(
        JsonElement timings,
        string property)
    {
        var value = timings
            .GetProperty(property)
            .GetString();

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException(
                $"Missing prayer time: {property}");
        }

        var timePart = value.Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries)[0];

        return TimeOnly.ParseExact(
            timePart,
            "HH:mm",
            CultureInfo.InvariantCulture);
    }
}
