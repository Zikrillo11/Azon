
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

        // Namoz vaqtidan keyingi 5 daqiqa ichida yuborish.
        if (currentTime < prayerTime ||
            currentTime >= prayerTime.AddMinutes(5))
            return;

        var existingLog = userLogs.FirstOrDefault(x =>
            x.PrayerDate == prayerDate &&
            x.PrayerType == prayerType);

        if (existingLog?.Status is NotificationStatus.Sent
            or NotificationStatus.Cancelled)
            return;

        NotificationLog log;

        if (existingLog is null)
        {
            log = new NotificationLog
            {
                UserId = userId,
                PrayerDate = prayerDate,
                PrayerType = prayerType,
                Status = NotificationStatus.Pending
            };

            log = await logRepository.CreateAsync(log);
            userLogs.Add(log);
        }
        else
        {
            log = existingLog;
            log.Status = NotificationStatus.Pending;
            log.ErrorMessage = null;
            log.SentAtUtc = null;

            await logRepository.UpdateAsync(log);
        }

        try
        {
            var message =
                $"🕌 {prayerName} namozi vaqti bo‘ldi!\n\n" +
                "Namozingizni ado etishni unutmang.";

            await _telegram.SendMessageAsync(
                telegramUserId,
                message,
                cancellationToken);

            log.Status = NotificationStatus.Sent;
            log.SentAtUtc = DateTime.UtcNow;
            log.ErrorMessage = null;

            await logRepository.UpdateAsync(log);

            _logger.LogInformation(
                "Notification sent. UserId: {UserId}, Prayer: {Prayer}",
                userId, prayerType);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            log.Status = NotificationStatus.Failed;
            log.ErrorMessage = ex.Message.Length > 1000
                ? ex.Message[..1000]
                : ex.Message;

            await logRepository.UpdateAsync(log);

            _logger.LogError(ex,
                "Notification failed. UserId: {UserId}, Prayer: {Prayer}",
                userId, prayerType);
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
