using PatiCore.Data;
using PatiCore.Models.Entities;

namespace PatiCore.Services;

public static class AvailabilityHelper
{
    // hekimin saatlerini klinik saatlerine göre kısaltır, hiç uymayan günü siler
    public static void FitToClinicHours(
        ApplicationDbContext context,
        IEnumerable<VeterinarianAvailability> availabilities,
        TimeOnly openingTime,
        TimeOnly closingTime)
    {
        foreach (var availability in availabilities)
        {
            if (availability.StartTime < openingTime) availability.StartTime = openingTime;
            if (availability.EndTime > closingTime) availability.EndTime = closingTime;

            if (availability.EndTime <= availability.StartTime)
                context.VeterinarianAvailabilities.Remove(availability);
        }
    }
}
