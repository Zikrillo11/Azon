
namespace Azon.Shared.DTOs.PrayerTimeDTOs;

public class PrayerTimeForNextResultDto
{
    public long CityId { get; set; }
    public string CityName { get; set; } = string.Empty;
    public string NextPrayerName { get; set; } = string.Empty;
    public DateTime NextPrayerDateTime { get; set; }
    public string TimeRemaining { get; set; } = string.Empty;
}
