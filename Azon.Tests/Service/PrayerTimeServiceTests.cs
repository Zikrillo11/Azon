
using AutoMapper;
using Azon.BLL.Services;
using Azon.DAL.Repositories.Interfaces;
using Azon.Domain.Entities;
using Azon.Shared.DTOs.PrayerTimeDTOs;
using FluentValidation;
using Moq;
using Xunit;

namespace Azon.Tests.Services;

public class PrayerTimeServiceTests
{
    private readonly Mock<IPrayerTimeRepository> _prayerTimeRepository = new();
    private readonly Mock<ICityRepository> _cityRepository = new();
    private readonly Mock<IMapper> _mapper = new();
    private readonly Mock<IValidator<PrayerTimeForCreateDto>> _createValidator = new();
    private readonly Mock<IValidator<PrayerTimeForUpdateDto>> _updateValidator = new();

    private PrayerTimeService CreateService()
    {
        return new PrayerTimeService(
            _prayerTimeRepository.Object,
            _cityRepository.Object,
            _mapper.Object,
            _createValidator.Object,
            _updateValidator.Object);
    }

    private static City CreateCity(long id, string timeZoneId)
    {
        return new City
        {
            Id = id,
            Name = "Farg'ona",
            CountryCode = "UZ",
            TimeZoneId = timeZoneId
        };
    }

    [Fact]
    public async Task GetNextPrayerAsync_CityDoesNotExist_ReturnsNull()
    {
        const long cityId = 999;

        _cityRepository
            .Setup(x => x.GetByIdAsync(cityId))
            .ReturnsAsync((City?)null);

        var result = await CreateService().GetNextPrayerAsync(cityId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetNextPrayerAsync_TimeZoneIsMissing_ThrowsException()
    {
        const long cityId = 1;

        _cityRepository
            .Setup(x => x.GetByIdAsync(cityId))
            .ReturnsAsync(CreateCity(cityId, ""));

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService().GetNextPrayerAsync(cityId));
    }

    [Fact]
    public async Task GetNextPrayerAsync_TodayPrayerTimesNotFound_ReturnsNull()
    {
        const long cityId = 1;

        _cityRepository
            .Setup(x => x.GetByIdAsync(cityId))
            .ReturnsAsync(CreateCity(cityId, "Asia/Tashkent"));

        _prayerTimeRepository
            .Setup(x => x.GetByCityAndDateAsync(
                cityId,
                It.IsAny<DateOnly>()))
            .ReturnsAsync((PrayerTime?)null);

        var result = await CreateService().GetNextPrayerAsync(cityId);

        Assert.Null(result);

        _prayerTimeRepository.Verify(
            x => x.GetByCityAndDateAsync(
                cityId,
                It.IsAny<DateOnly>()),
            Times.Once);
    }
}
