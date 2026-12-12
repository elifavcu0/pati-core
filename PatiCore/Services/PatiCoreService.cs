using System.Runtime.InteropServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PatiCore.Data;
using PatiCore.Models.Entities;
using PatiCore.Models.DTOs;

namespace PatiCore.Services;

public class PatiCoreService : IPatiCoreService
{
    private readonly ApplicationDbContext _context;

    public PatiCoreService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int serviceId, DateOnly date, int? veterinarianId = null)
    {
        // 9999-12-31 gelirse alttaki AddDays hata veriyor
        if (date == DateOnly.MaxValue)
            return new List<AvailableSlotDto>();

        var service = await _context.Services
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service == null || service.Clinic == null)
            return new List<AvailableSlotDto>();

        var vetQuery = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .Where(v => v.ClinicId == service.ClinicId &&
                        v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId));

        if (veterinarianId.HasValue)
        {
            vetQuery = vetQuery.Where(v => v.Id == veterinarianId.Value);
        }

        var vets = await vetQuery.OrderBy(v => v.FullName).ToListAsync();
        if (!vets.Any())
            return new List<AvailableSlotDto>();

        var vetIds = vets.Select(v => v.Id).ToList();
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var existingAppointments = await _context.Appointments
            .Where(a => vetIds.Contains(a.VeterinarianId) &&
                        a.Status != AppointmentStatus.Rejected &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd)
            .ToListAsync();

        var slots = new List<AvailableSlotDto>();
        var now = DateTime.Now;

        foreach (var vet in vets)
        {
            var availability = vet.Availabilities
                .FirstOrDefault(a => a.DayOfWeek == date.DayOfWeek && a.IsAvailable);

            if (availability == null)
                continue;

            var vetAppointments = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var cursor = date.ToDateTime(availability.StartTime);
            var shiftEnd = date.ToDateTime(availability.EndTime);

            // yarım saat arayla bakıyorum, hizmet süresi sığıyorsa ve boşsa ekliyorum
            while (cursor.AddMinutes(service.DurationMinutes) <= shiftEnd)
            {
                var candidateEnd = cursor.AddMinutes(service.DurationMinutes);

                if (cursor > now)
                {
                    bool hasOverlap = vetAppointments.Any(existing =>
                    {
                        var existingStart = existing.AppointmentDateTime;
                        var existingEnd = existing.AppointmentDateTime.AddMinutes(existing.DurationMinutes);
                        return cursor < existingEnd && candidateEnd > existingStart;
                    });

                    if (!hasOverlap)
                    {
                        slots.Add(new AvailableSlotDto
                        {
                            VeterinarianId = vet.Id,
                            VeterinarianName = vet.FullName,
                            Specialization = vet.Specialization,
                            ClinicName = service.Clinic.Name,
                            Date = date,
                            StartTime = TimeOnly.FromDateTime(cursor),
                            EndTime = TimeOnly.FromDateTime(candidateEnd),
                            StartDateTime = cursor
                        });
                    }
                }

                cursor = cursor.AddMinutes(30);
            }
        }

        return slots.OrderBy(s => s.StartTime).ThenBy(s => s.VeterinarianName).ToList();
    }

    public async Task<(bool Success, string Message, Appointment? Appointment)> CreateAppointmentAsync(
        string ownerUserId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime)
    {
        // iki kişi aynı anda aynı saati almasın diye hekimi kilitliyorum
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await LockVeterinarianAsync(veterinarianId);

        var validation = await ValidateAppointmentRulesAsync(
            ownerUserId, petId, veterinarianId, serviceId, appointmentDateTime, excludeAppointmentId: null);

        if (!validation.IsValid)
            return (false, validation.ErrorMessage!, null);

        var service = validation.Service!;

        var appointment = new Appointment
        {
            PetId = petId,
            VeterinarianId = veterinarianId,
            ServiceId = serviceId,
            AppointmentDateTime = appointmentDateTime,
            DurationMinutes = service.DurationMinutes,
            Price = service.Price,
            Status = AppointmentStatus.Pending,
            CreatedAt = DateTime.Now
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return (true, "Randevu talebiniz oluşturuldu ve veteriner hekim onayına gönderildi.", appointment);
    }

    public async Task<(bool Success, string Message)> UpdatePendingAppointmentAsync(
        int appointmentId,
        string ownerUserId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime)
    {
        // create ile aynı sebepten kilit var
        await using var transaction = await _context.Database.BeginTransactionAsync();
        await LockVeterinarianAsync(veterinarianId);

        var existing = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Pet!.OwnerId == ownerUserId);

        if (existing == null)
            return (false, "Randevu kaydı bulunamadı.");

        if (existing.Status != AppointmentStatus.Pending)
            return (false, "Yalnızca 'Bekliyor' durumundaki randevular güncellenebilir.");

        var validation = await ValidateAppointmentRulesAsync(
            ownerUserId, petId, veterinarianId, serviceId, appointmentDateTime, excludeAppointmentId: appointmentId);

        if (!validation.IsValid)
            return (false, validation.ErrorMessage!);

        var service = validation.Service!;

        existing.PetId = petId;
        existing.VeterinarianId = veterinarianId;
        existing.ServiceId = serviceId;
        existing.AppointmentDateTime = appointmentDateTime;
        existing.DurationMinutes = service.DurationMinutes;
        existing.Price = service.Price;

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, "Randevu bilgileriniz güncellendi.");
    }

    // kilit transaction bitince kalkıyor
    private async Task LockVeterinarianAsync(int veterinarianId)
    {
        await _context.Veterinarians
            .FromSql($"SELECT * FROM Veterinarians WITH (UPDLOCK, ROWLOCK) WHERE Id = {veterinarianId}")
            .AsNoTracking()
            .ToListAsync();
    }

    private async Task<(bool IsValid, string? ErrorMessage, Service? Service)> ValidateAppointmentRulesAsync(
        string ownerUserId,
        int petId,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime,
        int? excludeAppointmentId)
    {
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.Id == petId && p.OwnerId == ownerUserId);

        if (pet == null)
            return (false, "Seçilen evcil hayvan bulunamadı veya size ait değil.", null);

        var service = await _context.Services.FindAsync(serviceId);
        if (service == null)
            return (false, "Seçilen hizmet bulunamadı.", null);

        var vet = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == veterinarianId);

        if (vet == null)
            return (false, "Seçilen veteriner hekim bulunamadı.", null);

        if (vet.ClinicId != service.ClinicId)
            return (false, "Seçilen veteriner hekim ve hizmet aynı kliniğe ait olmalıdır.", null);

        if (!vet.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))
            return (false, $"{vet.FullName}, '{service.Name}' hizmetini vermemektedir.", null);

        if (appointmentDateTime <= DateTime.Now)
            return (false, "Geçmiş bir tarih veya saate randevu alınamaz.", null);

        if (appointmentDateTime.Year > 2100)
            return (false, "Geçerli bir randevu tarihi giriniz.", null);

        var endDateTime = appointmentDateTime.AddMinutes(service.DurationMinutes);
        if (endDateTime.Date != appointmentDateTime.Date)
            return (false, "Randevu süresi gün bitimini aşamaz.", null);

        var availability = vet.Availabilities
            .FirstOrDefault(a => a.DayOfWeek == appointmentDateTime.DayOfWeek && a.IsAvailable);

        if (availability == null)
            return (false, $"{vet.FullName} seçilen günde çalışmamaktadır.", null);

        var requestedStart = TimeOnly.FromDateTime(appointmentDateTime);
        var requestedEnd = TimeOnly.FromDateTime(endDateTime);

        if (requestedStart < availability.StartTime || requestedEnd > availability.EndTime)
        {
            return (false,
                $"{vet.FullName} bu günde yalnızca {availability.StartTime:HH:mm} - {availability.EndTime:HH:mm} saatleri arasında hizmet vermektedir (Hizmet süresi: {service.DurationMinutes} dk).",
                null);
        }

        // 11:07 gibi ara saatler olmasın
        if ((requestedStart - availability.StartTime).Ticks % TimeSpan.FromMinutes(30).Ticks != 0)
            return (false, "Lütfen listelenen uygun saatlerden birini seçiniz.", null);

        var dayStart = appointmentDateTime.Date;
        var dayEnd = dayStart.AddDays(1);

        var activeAppointments = await _context.Appointments
            .Where(a => a.VeterinarianId == veterinarianId &&
                        a.Status != AppointmentStatus.Rejected &&
                        a.Status != AppointmentStatus.Cancelled &&
                        a.AppointmentDateTime >= dayStart &&
                        a.AppointmentDateTime < dayEnd &&
                        (!excludeAppointmentId.HasValue || a.Id != excludeAppointmentId.Value))
            .ToListAsync();

        // saatler birbirine giriyor mu
        var overlapping = activeAppointments.FirstOrDefault(existing =>
        {
            var existingStart = existing.AppointmentDateTime;
            var existingEnd = existing.AppointmentDateTime.AddMinutes(existing.DurationMinutes);
            return appointmentDateTime < existingEnd && endDateTime > existingStart;
        });

        if (overlapping != null)
        {
            var existingEnd = overlapping.AppointmentDateTime.AddMinutes(overlapping.DurationMinutes);
            return (false,
                $"Seçilen saat aralığı ({requestedStart:HH:mm} - {requestedEnd:HH:mm}), hekimin {overlapping.AppointmentDateTime:HH:mm} - {existingEnd:HH:mm} saatlerindeki mevcut randevusu ile çakışmaktadır.",
                null);
        }

        return (true, null, service);
    }
    public async Task<(bool Success, string Message)> CancelAppointmentAsync(
            int appointmentId,
            string ownerUserId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .FirstOrDefaultAsync(a => a.Id == appointmentId && a.Pet!.OwnerId == ownerUserId);

        if (appointment == null)
            return (false, "Randevu kaydı bulunamadı.");

        if (appointment.Status == AppointmentStatus.Completed)
            return (false, "Tamamlanmış randevular iptal edilemez.");

        if (appointment.Status == AppointmentStatus.Cancelled)
            return (false, "Bu randevu zaten iptal edilmiş.");

        if (appointment.Status == AppointmentStatus.Rejected)
            return (false, "Reddedilmiş randevular iptal edilemez.");

        appointment.Status = AppointmentStatus.Cancelled;
        await _context.SaveChangesAsync();

        return (true, "Randevunuz iptal edildi. Durum hem sizin listenizde hem de hekim panelinde 'İptal Edildi' olarak güncellendi.");
    }
    public async Task<(bool Success, string Message)> ChangeAppointmentStatusAsync(int appointmentId, string actorUserId, bool isAdmin, AppointmentStatus newStatus)
    {
        if (newStatus != AppointmentStatus.Approved && newStatus != AppointmentStatus.Rejected) return (false, "Geçersiz randevu durum güncellemesi.");

        var appointment = await _context.Appointments.Include(a => a.Veterinarian).FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null) return (false, "Randevu kaydı bulunamadı.");

        if (!isAdmin && appointment.Veterinarian?.UserId != actorUserId) return (false, "Bu randevu üzerinde işlem yapma yetkiniz bulunmamaktadır.");

        if (appointment.Status != AppointmentStatus.Pending) return (false, "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.");

        appointment.Status = newStatus;
        await _context.SaveChangesAsync();

        var actionText = newStatus == AppointmentStatus.Approved ? "onaylandı" : "reddedildi";
        return (true, $"Randevu talebi başarıyla {actionText}");
    }

    public async Task<(bool Success, string Message)> CompleteAppointmentAsync(int appointmentId, string actorUserId, bool isAdmin, string examinationNote)
    {
        if (string.IsNullOrWhiteSpace(examinationNote)) return (false, "Muayene notu boş bırakılamaz.");

        var appointment = await _context.Appointments.Include(a => a.Veterinarian).FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment == null) return (false, "Randevu kaydı bulunamadı.");

        if (!isAdmin && appointment.Veterinarian?.UserId != actorUserId) return (false, "Bu randevuya muayene notu girme yetkiniz bulunmamaktadır.");

        if (appointment.Status != AppointmentStatus.Approved && appointment.Status != AppointmentStatus.Completed)
            return (false, "Yalnızca 'Onaylandı' veya 'Tamamlandı' durumundaki randevulara muayene notu girilebilir.");

        if (appointment.AppointmentDateTime.Date > DateTime.Today)
            return (false, "Günü gelmemiş bir randevu tamamlanamaz.");

        appointment.ExaminationNote = examinationNote.Trim();
        appointment.Status = AppointmentStatus.Completed;
        await _context.SaveChangesAsync();

        return (true, "Muayene notu kaydedildi ve randevu 'Tamamlandı' olarak işaretlendi.");
    }

    public async Task<List<VeterinarianDto>> GetVeterinariansAsync(int? clinicId = null, string? specialization = null)
    {
        var query = _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
                .ThenInclude(vs => vs.Service)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(v => v.ClinicId == clinicId.Value);
        }

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var term = specialization.Trim().ToLower();
            query = query.Where(v => v.Specialization.ToLower().Contains(term));
        }

        return await query
            .OrderBy(v => v.Clinic!.Name)
            .ThenBy(v => v.FullName)
            .Select(v => new VeterinarianDto
            {
                Id = v.Id,
                FullName = v.FullName,
                Specialization = v.Specialization,
                Bio = v.Bio,
                ClinicId = v.ClinicId,
                ClinicName = v.Clinic != null ? v.Clinic.Name : "-",
                Services = v.VeterinarianServices
                    .Where(vs => vs.Service != null)
                    .Select(vs => vs.Service!.Name)
                    .OrderBy(name => name)
                    .ToList()
            })
            .ToListAsync();
    }

    public async Task<PetVaccinationReportDto?> GetPetVaccinationReportAsync(int petId, string? ownerUserId = null)
    {
        var query = _context.Pets
            .Include(p => p.Vaccinations)
            .Where(p => p.Id == petId);

        if (!string.IsNullOrEmpty(ownerUserId))
        {
            query = query.Where(p => p.OwnerId == ownerUserId);
        }

        var pet = await query.FirstOrDefaultAsync();
        if (pet == null)
            return null;

        return MapToVaccinationReport(pet);
    }

    public async Task<PetVaccinationReportDto?> GetPetVaccinationReportByNameAsync(string petName, string ownerUserId)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return null;

        var normalized = petName.Trim().ToLower();
        var pet = await _context.Pets
            .Include(p => p.Vaccinations)
            .FirstOrDefaultAsync(p => p.OwnerId == ownerUserId && p.Name.ToLower() == normalized);

        if (pet == null)
            return null;

        return MapToVaccinationReport(pet);
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync(int? clinicId = null)
    {
        var servicesQuery = _context.Services
            .Include(s => s.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            servicesQuery = servicesQuery.Where(s => s.ClinicId == clinicId.Value);
        }

        var services = await servicesQuery
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .ToListAsync();

        var serviceIds = services.Select(s => s.Id).ToList();

        var appointments = await _context.Appointments
            .Where(a => serviceIds.Contains(a.ServiceId))
            .ToListAsync();

        return services.Select(s =>
        {
            var srvAppointments = appointments.Where(a => a.ServiceId == s.Id).ToList();

            return new ServiceRevenueReportDto
            {
                ServiceId = s.Id,
                ServiceName = s.Name,
                ClinicName = s.Clinic?.Name ?? "-",
                TotalAppointments = srvAppointments.Count,
                CompletedAppointments = srvAppointments.Count(a => a.Status == AppointmentStatus.Completed),
                ActiveAppointments = srvAppointments.Count(a => a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Approved),
                CancelledOrRejectedAppointments = srvAppointments.Count(a => a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.Rejected),
                PotentialRevenue = srvAppointments
                    .Where(a => a.Status != AppointmentStatus.Cancelled && a.Status != AppointmentStatus.Rejected)
                    .Sum(a => a.Price),
                RealizedRevenue = srvAppointments
                    .Where(a => a.Status == AppointmentStatus.Completed)
                    .Sum(a => a.Price)
            };
        }).ToList();
    }

    private static PetVaccinationReportDto MapToVaccinationReport(Pet pet)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);

        var past = pet.Vaccinations
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccinationItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                Status = "Uygulandı",
                Notes = v.Notes
            })
            .ToList();

        var upcoming = pet.Vaccinations
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new VaccinationItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                Status = v.NextDueDate!.Value <= today.AddDays(30) ? "Yaklaşıyor (30 gün içinde)" : "Planlandı",
                Notes = v.Notes
            })
            .ToList();

        return new PetVaccinationReportDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            PastVaccinations = past,
            UpcomingVaccinations = upcoming
        };
    }

    public async Task<List<object>> GetServicesCatalogAsync(int? clinicId = null)
    {
        var query = _context.Services
            .Include(s => s.Clinic)
            .AsQueryable();

        if (clinicId.HasValue)
        {
            query = query.Where(s => s.ClinicId == clinicId.Value);
        }

        return await query
            .OrderBy(s => s.Clinic!.Name)
            .ThenBy(s => s.Name)
            .Select(s => (object)new
            {
                ServiceId = s.Id,
                ServiceName = s.Name,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic != null ? s.Clinic.Name : "-",
                DurationMinutes = s.DurationMinutes,
                Price = s.Price
            })
            .ToListAsync();
    }

    public async Task<(bool Success, string Message, Appointment? Appointment)> CreateAppointmentByPetNameAsync(
        string ownerUserId,
        string petName,
        int veterinarianId,
        int serviceId,
        DateTime appointmentDateTime)
    {
        if (string.IsNullOrWhiteSpace(petName))
            return (false, "Evcil hayvan adı boş bırakılamaz.", null);

        var normalized = petName.Trim().ToLower();
        var pet = await _context.Pets
            .FirstOrDefaultAsync(p => p.OwnerId == ownerUserId && p.Name.ToLower() == normalized);

        if (pet == null)
            return (false, $"Hesabınızda '{petName}' adında kayıtlı bir evcil hayvan bulunamadı.", null);

        return await CreateAppointmentAsync(ownerUserId, pet.Id, veterinarianId, serviceId, appointmentDateTime);
    }
}