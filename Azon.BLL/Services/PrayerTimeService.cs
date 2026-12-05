
using AutoMapper;
using Azon.BLL.Interfaces;
using Azon.DAL.Repositories.Interfaces;
using Azon.Domain.Entities;
using Azon.Shared.DTOs.PrayerTimeDTOs;
using FluentValidation;

namespace Azon.BLL.Services;

public class PrayerTimeService : IPrayerTimeService
{
    private readonly IPrayerTimeRepository _prayerTimeRepository;
    private readonly ICityRepository _cityRepository;
    private readonly IMapper _mapper;
    private readonly IValidator<PrayerTimeForCreateDto> _createValidator;
    private readonly IValidator<PrayerTimeForUpdateDto> _updateValidator;

    public PrayerTimeService(
        IPrayerTimeRepository prayerTimeRepository,
        ICityRepository cityRepository,
        IMapper mapper,
        IValidator<PrayerTimeForCreateDto> createValidator,
        IValidator<PrayerTimeForUpdateDto> updateValidator)
    {
        _prayerTimeRepository = prayerTimeRepository;
        _cityRepository = cityRepository;
        _mapper = mapper;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<PrayerTimeForResultDto?> GetByIdAsync(long id)
    {
        var prayerTime = await _prayerTimeRepository.GetByIdAsync(id);

        return prayerTime is null
            ? null
            : _mapper.Map<PrayerTimeForResultDto>(prayerTime);
    }

    public async Task<PrayerTimeForResultDto?> GetByCityAndDateAsync(
        long cityId,
        DateOnly date)
    {
        var prayerTime = await _prayerTimeRepository
            .GetByCityAndDateAsync(cityId, date);

        return prayerTime is null
            ? null
            : _mapper.Map<PrayerTimeForResultDto>(prayerTime);
    }

    public async Task<IEnumerable<PrayerTimeForResultDto>> GetByCityIdAsync(
        long cityId)
    {
        var prayerTimes =
            await _prayerTimeRepository.GetByCityIdAsync(cityId);

        return _mapper.Map<IEnumerable<PrayerTimeForResultDto>>(
            prayerTimes);
    }

    public async Task<PrayerTimeForResultDto> CreateAsync(
        PrayerTimeForCreateDto dto)
    {
        await _createValidator.ValidateAndThrowAsync(dto);

        var prayerTime = _mapper.Map<PrayerTime>(dto);

        var createdPrayerTime =
            await _prayerTimeRepository.CreateAsync(prayerTime);

        return _mapper.Map<PrayerTimeForResultDto>(createdPrayerTime);
    }

    public async Task<PrayerTimeForResultDto?> UpdateAsync(
        PrayerTimeForUpdateDto dto)
    {
        await _updateValidator.ValidateAndThrowAsync(dto);

        var existingPrayerTime =
            await _prayerTimeRepository.GetByIdAsync(dto.Id);

        if (existingPrayerTime is null)
            return null;

        _mapper.Map(dto, existingPrayerTime);

        var updatedPrayerTime =
            await _prayerTimeRepository.UpdateAsync(existingPrayerTime);

        return _mapper.Map<PrayerTimeForResultDto>(updatedPrayerTime);
    }

    public async Task<bool> DeleteAsync(long id)
    {
        var prayerTime =
            await _prayerTimeRepository.GetByIdAsync(id);

        if (prayerTime is null)
            return false;

        return await _prayerTimeRepository.DeleteAsync(id);
    }

    public async Task<PrayerTimeForNextResultDto?> GetNextPrayerAsync(
        long cityId)
    {
        var city = await _cityRepository.GetByIdAsync(cityId);

        if (city is null)
            return null;

        if (string.IsNullOrWhiteSpace(city.TimeZoneId))
            throw new InvalidOperationException(
                $"City {cityId} does not have a TimeZoneId.");

        TimeZoneInfo timeZone;

        try
        {
            timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                city.TimeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException(
                $"Unknown time zone: {city.TimeZoneId}", ex);
        }
        catch (InvalidTimeZoneException ex)
        {
            throw new InvalidOperationException(
                $"Invalid time zone: {city.TimeZoneId}", ex);
        }

        var localNow = TimeZoneInfo.ConvertTimeFromUtc(
            DateTime.UtcNow,
            timeZone);

        var today = DateOnly.FromDateTime(localNow);
        var tomorrow = today.AddDays(1);
        var currentTime = TimeOnly.FromDateTime(localNow);

        var todayTimes =
            await _prayerTimeRepository.GetByCityAndDateAsync(
                cityId, today);

        if (todayTimes is null)
            return null;

        var prayers = new List<(string Name, TimeOnly Time)>
        {
            ("Bomdod", todayTimes.Fajr),
            ("Peshin", todayTimes.Dhuhr),
            ("Asr", todayTimes.Asr),
            ("Shom", todayTimes.Maghrib),
            ("Xufton", todayTimes.Isha)
        };

        var nextPrayer = prayers
            .FirstOrDefault(x => x.Time > currentTime);

        DateTime nextPrayerDateTime;

        if (!string.IsNullOrEmpty(nextPrayer.Name))
        {
            nextPrayerDateTime =
                today.ToDateTime(nextPrayer.Time);
        }
        else
        {
            var tomorrowTimes =
                await _prayerTimeRepository.GetByCityAndDateAsync(
                    cityId, tomorrow);

            if (tomorrowTimes is null)
                return null;

            nextPrayer = ("Bomdod", tomorrowTimes.Fajr);

            nextPrayerDateTime =
                tomorrow.ToDateTime(nextPrayer.Time);
        }

        var remaining = nextPrayerDateTime - localNow;

        return new PrayerTimeForNextResultDto
        {
            CityId = city.Id,
            CityName = city.Name,
            NextPrayerName = nextPrayer.Name,
            NextPrayerDateTime = nextPrayerDateTime,
            TimeRemaining =
                $"{(int)remaining.TotalHours:D2}:" +
                $"{remaining.Minutes:D2}:" +
                $"{remaining.Seconds:D2}"
        };
    }
}
