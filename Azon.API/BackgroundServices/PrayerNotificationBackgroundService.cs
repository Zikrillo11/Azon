
using Azon.BLL.Interfaces;
using Azon.DAL.Repositories.Interfaces;
using Azon.Domain.Entities;
using Azon.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Azon.API.BackgroundServices;

public sealed class PrayerNotificationBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITelegramMessageSender _telegram;
    private readonly ILogger<PrayerNotificationBackgroundService> _logger;

    private static readonly TimeZoneInfo UzbekistanTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Asia/Tashkent");

    public PrayerNotificationBackgroundService(
        IServiceScopeFactory scopeFactory,
        ITelegramMessageSender telegram,
        ILogger<PrayerNotificationBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _telegram = telegram;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Prayer notification service started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessNotificationsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Prayer notification processing failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }

        _logger.LogInformation("Prayer notification service stopped.");
    }

    private async Task ProcessNotificationsAsync(CancellationToken cancellationToken)
    {
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow, UzbekistanTimeZone);

        var prayerDate = DateOnly.FromDateTime(localNow);
        var currentTime = TimeOnly.FromDateTime(localNow);

        using var scope = _scopeFactory.CreateScope();

        var preferenceRepository =
            scope.ServiceProvider.GetRequiredService<IUserPreferenceRepository>();

        var prayerTimeRepository =
            scope.ServiceProvider.GetRequiredService<IPrayerTimeRepository>();

        var notificationLogRepository =
            scope.ServiceProvider.GetRequiredService<INotificationLogRepository>();

        var preferences = await preferenceRepository.GetAllAsync();

        foreach (var preference in preferences)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = preference.User;

            if (user is null ||
                !user.IsActive ||
                !preference.NotificationsEnabled ||
                user.TelegramUserId <= 0)
            {
                continue;
            }

            var prayerTimes = await prayerTimeRepository
                .GetByCityAndDateAsync(preference.CityId, prayerDate);

            if (prayerTimes is null)
                continue;

            var userLogs = (await notificationLogRepository
                .GetByUserIdAsync(user.Id)).ToList();

            await TrySendAsync(
                user.Id, user.TelegramUserId, prayerDate,
                PrayerType.Fajr, prayerTimes.Fajr,
                preference.FajrNotificationEnabled,
                "Bomdod", currentTime, userLogs,
                notificationLogRepository, cancellationToken);

            await TrySendAsync(
                user.Id, user.TelegramUserId, prayerDate,
                PrayerType.Dhuhr, prayerTimes.Dhuhr,
                preference.DhuhrNotificationEnabled,
                "Peshin", currentTime, userLogs,
                notificationLogRepository, cancellationToken);

            await TrySendAsync(
                user.Id, user.TelegramUserId, prayerDate,
                PrayerType.Asr, prayerTimes.Asr,
                preference.AsrNotificationEnabled,
                "Asr", currentTime, userLogs,
                notificationLogRepository, cancellationToken);

            await TrySendAsync(
                user.Id, user.TelegramUserId, prayerDate,
                PrayerType.Maghrib, prayerTimes.Maghrib,
                preference.MaghribNotificationEnabled,
                "Shom", currentTime, userLogs,
                notificationLogRepository, cancellationToken);

            await TrySendAsync(
                user.Id, user.TelegramUserId, prayerDate,
                PrayerType.Isha, prayerTimes.Isha,
                preference.IshaNotificationEnabled,
                "Xufton", currentTime, userLogs,
                notificationLogRepository, cancellationToken);
        }
    }

    private async Task TrySendAsync(
        long userId,
        long telegramUserId,
        DateOnly prayerDate,
        PrayerType prayerType,
        TimeOnly prayerTime,
        bool enabled,
        string prayerName,
        TimeOnly currentTime,
        List<NotificationLog> userLogs,
        INotificationLogRepository logRepository,
        CancellationToken cancellationToken)
    {
        if (!enabled)
            return;

        // Faqat namoz vaqti boshlanganidan keyingi bir daqiqada yuboriladi.
        if (currentTime < prayerTime ||
            currentTime >= prayerTime.AddMinutes(1))
            return;

        var alreadySent = userLogs.Any(x =>
            x.PrayerDate == prayerDate &&
            x.PrayerType == prayerType &&
            x.Status.ToString().Equals("Sent",
                StringComparison.OrdinalIgnoreCase));

        if (alreadySent)
            return;

        try
        {
            var message =
                $"🕌 {prayerName} namozi vaqti bo‘ldi!\n\n" +
                "Namozingizni ado etishni unutmang.";

            await _telegram.SendMessageAsync(
                telegramUserId, message, cancellationToken);

            var log = new NotificationLog
            {
                UserId = userId,
                PrayerDate = prayerDate,
                PrayerType = prayerType,
                Status = ParseStatus("Sent")
            };

            await logRepository.CreateAsync(log);
            userLogs.Add(log);

            _logger.LogInformation(
                "Prayer notification sent. UserId: {UserId}, Prayer: {Prayer}",
                userId, prayerType);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex,
                "Failed to send {Prayer} notification to user {UserId}.",
                prayerType, userId);

            var failedLog = new NotificationLog
            {
                UserId = userId,
                PrayerDate = prayerDate,
                PrayerType = prayerType,
                Status = ParseStatus("Failed"),
                ErrorMessage = ex.Message
            };

            await logRepository.CreateAsync(failedLog);
            userLogs.Add(failedLog);
        }
    }

    private static NotificationStatus ParseStatus(string value)
    {
        return Enum.TryParse<NotificationStatus>(
            value, true, out var status)
            ? status
            : NotificationStatus.Pending;
    }
}
