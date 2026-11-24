using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PatiCore.Models.Entities;

namespace PatiCore.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        // Bekleyen migration varsa otomatik uygula
        await context.Database.MigrateAsync();

        // 1. ROLLERİ OLUŞTUR (Admin, Veteriner, Uye)
        string[] roles = { "Admin", "Veteriner", "Uye" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. ZORUNLU ADMIN KULLANCISINI OLUŞTUR
        var adminEmail = "g231210023@sakarya.edu.tr";
        if (await userManager.FindByEmailAsync(adminEmail) == null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Elif Avcu (Admin)",
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(adminUser, "sau");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, "Admin");
            }
        }

        // 3. ÖRNEK KLİNİKLERİ OLUŞTUR (Çoklu Klinik Yapısı)
        if (!await context.Clinics.AnyAsync())
        {
            var clinic1 = new Clinic
            {
                Name = "SAÜ Veteriner Kliniği",
                Address = "Kemalpaşa Mah. Üniversite Cad. No:42, Serdivan/Sakarya",
                Phone = "0264 555 01 01",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(19, 0)
            };

            var clinic2 = new Clinic
            {
                Name = "Venüs Veteriner Kliniği",
                Address = "Cumhuriyet Mah. Atatürk Bulvarı No:18, Adapazarı/Sakarya",
                Phone = "0264 555 02 02",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0)
            };

            context.Clinics.AddRange(clinic1, clinic2);
            await context.SaveChangesAsync();

            // 4. KLİNİKLERE AİT HİZMETLERİ OLUŞTUR
            var s1Muayene = new Service { Name = "Genel Muayene", Description = "Detaylı fiziksel muayene ve sağlık kontrolü", DurationMinutes = 30, Price = 500m, ClinicId = clinic1.Id };
            var s1Asi = new Service { Name = "Karma Aşı Uygulaması", Description = "Yıllık koruyucu karma aşı ve pasaport işleme", DurationMinutes = 20, Price = 650m, ClinicId = clinic1.Id };
            var s1Kisirlastirma = new Service { Name = "Kısırlaştırma Operasyonu", Description = "Genel anestezi altında steril operasyon", DurationMinutes = 90, Price = 3500m, ClinicId = clinic1.Id };

            var s2Muayene = new Service { Name = "Genel Muayene", Description = "Kapsamlı klinik kontrol", DurationMinutes = 30, Price = 480m, ClinicId = clinic2.Id };
            var s2Dis = new Service { Name = "Diş Temizliği ve Bakım", Description = "Ultrasonik diş taşı temizliği", DurationMinutes = 45, Price = 1200m, ClinicId = clinic2.Id };
            var s2Tras = new Service { Name = "Tıraş ve Hijyenik Bakım", Description = "Tüy kesimi, tırnak ve kulak bakımı", DurationMinutes = 60, Price = 750m, ClinicId = clinic2.Id };

            context.Services.AddRange(s1Muayene, s1Asi, s1Kisirlastirma, s2Muayene, s2Dis, s2Tras);
            await context.SaveChangesAsync();

            // 5. ÖRNEK VETERİNER HEKİMLER VE KULLANICI HESAPLARI
            var vet1User = new ApplicationUser
            {
                UserName = "ahmet@gmail.com",
                Email = "ahmet@gmail.com",
                FullName = "Veteriner Hekim Ahmet Yılmaz",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(vet1User, "vet123");
            await userManager.AddToRoleAsync(vet1User, "Veteriner");

            var vet1 = new Veterinarian
            {
                FullName = "Veteriner Hekim Ahmet Yılmaz",
                Specialization = "Küçük Hayvan Hekimliği ve Cerrahi",
                Bio = "10 yıllık küçük hayvan cerrahisi ve iç hastalıkları deneyimi.",
                ClinicId = clinic1.Id,
                UserId = vet1User.Id
            };

            var vet2User = new ApplicationUser
            {
                UserName = "elifabeth07@gmail.com",
                Email = "elifabeth07@gmail.com",
                FullName = "Veteriner Hekim Zeynep Kaya",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(vet2User, "vet123");
            await userManager.AddToRoleAsync(vet2User, "Veteriner");

            var vet2 = new Veterinarian
            {
                FullName = "Veteriner Hekim Zeynep Kaya",
                Specialization = "Dermatoloji ve Egzotik Hayvanlar",
                Bio = "Kedi, köpek ve egzotik evcil hayvan sağlığı uzmanı.",
                ClinicId = clinic2.Id,
                UserId = vet2User.Id
            };

            context.Veterinarians.AddRange(vet1, vet2);
            await context.SaveChangesAsync();

            // Hekim - Hizmet Eşleştirmeleri
            context.VeterinarianServices.AddRange(
                new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = s1Muayene.Id },
                new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = s1Asi.Id },
                new VeterinarianService { VeterinarianId = vet1.Id, ServiceId = s1Kisirlastirma.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = s2Muayene.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = s2Dis.Id },
                new VeterinarianService { VeterinarianId = vet2.Id, ServiceId = s2Tras.Id }
            );

            // Hekim Haftalık Müsaitlik Saatleri (Pazartesi - Cuma 09:00 - 17:00)
            DayOfWeek[] workDays = { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            foreach (var day in workDays)
            {
                context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet1.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                    IsAvailable = true
                });

                context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
                {
                    VeterinarianId = vet2.Id,
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0),
                    IsAvailable = true
                });
            }

            await context.SaveChangesAsync();
        }

        // 6. ÖRNEK HAYVAN SAHİBİ (ÜYE), EVCİL HAYVAN (PAMUK) VE AŞI KAYDI
        var memberEmail = "elifavcuu07@gmail.com";
        if (await userManager.FindByEmailAsync(memberEmail) == null)
        {
            var memberUser = new ApplicationUser
            {
                UserName = memberEmail,
                Email = memberEmail,
                FullName = "Elif Su Kaya",
                EmailConfirmed = true
            };

            var memberResult = await userManager.CreateAsync(memberUser, "uye123");
            if (memberResult.Succeeded)
            {
                await userManager.AddToRoleAsync(memberUser, "Uye");

                var mila = new Pet
                {
                    Name = "Mila",
                    Species = "Kedi",
                    Breed = "Tekir",
                    BirthDate = new DateOnly(2020, 11, 5),
                    Weight = 4.20m,
                    OwnerId = memberUser.Id
                };

                context.Pets.Add(mila);
                await context.SaveChangesAsync();

                context.Vaccinations.AddRange(
                    new Vaccination
                    {
                        VaccineName = "Kuduz Aşısı",
                        AdministeredDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-8)),
                        NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(4)),
                        Notes = "Yıllık rutin doz uygulandı.",
                        PetId = mila.Id
                    },
                    new Vaccination
                    {
                        VaccineName = "Karma Aşı",
                        AdministeredDate = DateOnly.FromDateTime(DateTime.Today.AddMonths(-11)),
                        NextDueDate = DateOnly.FromDateTime(DateTime.Today.AddDays(20)),
                        Notes = "Yaklaşan yıllık tekrar dozu.",
                        PetId = mila.Id
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}