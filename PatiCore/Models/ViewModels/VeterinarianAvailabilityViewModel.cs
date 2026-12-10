namespace PatiCore.Models.ViewModels;

public class VeterinarianAvailabilityViewModel
{
    public int VeterinarianId { get; set; }
    // Formdan gönderilmeyen başlık alanları; controller tarafından doldurulur
    public string? VeterinarianName { get; set; }
    public string? ClinicName { get; set; }
    public TimeOnly ClinicOpeningTime { get; set; }
    public TimeOnly ClinicClosingTime { get; set; }
    public List<DayAvailabilityItem> Days { get; set; } = new();
}

public class DayAvailabilityItem
{
    public DayOfWeek DayOfWeek { get; set; }
    public string DayName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}