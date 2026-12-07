using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using PatiCore.Services;

namespace PatiCore.Mcp;

[McpServerToolType]
public class PatiCoreMcpTools
{
    private readonly IPatiCoreService _patiCoreService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public PatiCoreMcpTools(
        IPatiCoreService patiCoreService,
        IHttpContextAccessor httpContextAccessor)
    {
        _patiCoreService = patiCoreService;
        _httpContextAccessor = httpContextAccessor;
    }

    private string GetAuthenticatedUserId()
    {
        var userId = _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            throw new UnauthorizedAccessException("Yetkilendirme başarısız. Lütfen geçerli bir MCP Bearer token kullanın.");

        return userId;
    }

    [McpServerTool(Name = "hizmetleri_listele")]
    [Description("Kliniklerde sunulan veteriner hizmetlerini, hizmet ID numaralarını, sürelerini ve ücretlerini listeler.")]
    public async Task<string> HizmetleriListele(
        [Description("İsteğe bağlı klinik ID filtresi. Boş bırakılırsa tüm kliniklerin hizmetleri döner.")] int? klinikId = null)
    {
        GetAuthenticatedUserId();
        var services = await _patiCoreService.GetServicesCatalogAsync(klinikId);
        return JsonSerializer.Serialize(services, JsonOptions);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ID ve tarih (YYYY-AA-GG formatında) için müsait olan veteriner hekimleri ve boş randevu saat aralıklarını listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmetin veritabanı ID numarası (örn: 1)")] int hizmetId,
        [Description("Sorgulanacak tarih (YYYY-AA-GG formatında, örn: 2026-12-15)")] string tarih)
    {
        GetAuthenticatedUserId();

        if (!DateOnly.TryParse(tarih, out var parsedDate))
            return "Hata: Tarih formatı geçersiz. Lütfen 'YYYY-AA-GG' formatında giriniz (Örn: 2026-12-15).";

        var slots = await _patiCoreService.GetAvailableSlotsAsync(hizmetId, parsedDate);
        if (!slots.Any())
            return $"{tarih} tarihinde hizmet ID={hizmetId} için uygun randevu saati bulunamadı.";

        var result = slots.Select(s => new
        {
            s.VeterinarianId,
            s.VeterinarianName,
            s.Specialization,
            s.ClinicName,
            Tarih = s.Date.ToString("yyyy-MM-dd"),
            Baslangic = s.StartTime.ToString("HH:mm"),
            Bitis = s.EndTime.ToString("HH:mm")
        });

        return JsonSerializer.Serialize(result, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Oturum açmış hayvan sahibine ait evcil hayvanın geçmiş aşılarını ve yaklaşan bir sonraki doz tarihlerini döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Sorgulanacak evcil hayvanın adı (örn: Mila, Pamuk)")] string hayvanAdi)
    {
        var userId = GetAuthenticatedUserId();

        var report = await _patiCoreService.GetPetVaccinationReportByNameAsync(hayvanAdi, userId);
        if (report == null)
            return $"Hesabınızda '{hayvanAdi}' adında kayıtlı bir evcil hayvan bulunamadı.";

        return JsonSerializer.Serialize(report, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Oturum açmış hayvan sahibinin evcil hayvanı için 'Bekliyor' durumunda yeni bir veteriner randevusu oluşturur. Hekim müsait değilse veya saat çakışması varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı (örn: Mila)")] string hayvanAdi,
        [Description("Alınacak hizmetin ID numarası")] int hizmetId,
        [Description("Veteriner hekimin ID numarası")] int veterinerId,
        [Description("Randevu tarih ve saati (YYYY-AA-GG HH:mm veya ISO formatında, örn: 2026-12-15 10:00)")] string tarihSaat)
    {
        var userId = GetAuthenticatedUserId();

        if (!DateTime.TryParse(tarihSaat, out var parsedDateTime))
            return "Hata: Tarih ve saat formatı geçersiz. Lütfen 'YYYY-AA-GG HH:mm' formatında giriniz (Örn: 2026-12-15 10:00).";

        var result = await _patiCoreService.CreateAppointmentByPetNameAsync(
            userId, hayvanAdi, veterinerId, hizmetId, parsedDateTime);

        if (!result.Success || result.Appointment == null)
            return $"Randevu oluşturulamadı: {result.Message}";

        var response = new
        {
            Basarili = true,
            Mesaj = result.Message,
            RandevuId = result.Appointment.Id,
            HayvanAdi = hayvanAdi,
            TarihSaat = result.Appointment.AppointmentDateTime.ToString("yyyy-MM-dd HH:mm"),
            SureDakika = result.Appointment.DurationMinutes,
            Ucret = result.Appointment.Price,
            Durum = result.Appointment.Status.ToString()
        };

        return JsonSerializer.Serialize(response, JsonOptions);
    }
}