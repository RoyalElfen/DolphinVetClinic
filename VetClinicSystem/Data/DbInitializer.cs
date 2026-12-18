using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        string[] roles = new[] { "Admin", "Veterinarian", "Customer" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // Ödevde zorunlu istenen öğrenci numaralı Admin hesaplarını uygulama açılışında otomatik ekledim.
        await EnsureUserAsync(
            userManager,
            email: "g231210033@sakarya.edu.tr",
            fullName: "Yunus Emre Kurnalı",
            password: "sau",
            role: "Admin");

        await EnsureUserAsync(
            userManager,
            email: "b241210552@sakarya.edu.tr",
            fullName: "Hasan Yahya Araboğa",
            password: "sau",
            role: "Admin");

        // Ek örnek yönetici hesabı
        await EnsureUserAsync(
            userManager,
            email: "admin@vetclinic.com",
            fullName: "Sistem Yöneticisi",
            password: "Admin123!",
            role: "Admin");

        // Veritabanında önceden kalma test veterinerleri varsa randevuları bozulmadan yeni isimlerine çevirdim.
        await UpgradeLegacyVetUserAsync(
            userManager,
            oldEmail: "dr.ayse@vetclinic.com",
            newEmail: "dr.yunus@vetclinic.com",
            newFullName: "Yunus Emre Kurnalı");

        await UpgradeLegacyVetUserAsync(
            userManager,
            oldEmail: "dr.mehmet@vetclinic.com",
            newEmail: "dr.anil@vetclinic.com",
            newFullName: "Anıl Ege Işık");

        var drYunusUser = await EnsureUserAsync(
            userManager,
            email: "dr.yunus@vetclinic.com",
            fullName: "Yunus Emre Kurnalı",
            password: "Vet123!",
            role: "Veterinarian");

        var drAnilUser = await EnsureUserAsync(
            userManager,
            email: "dr.anil@vetclinic.com",
            fullName: "Anıl Ege Işık",
            password: "Vet123!",
            role: "Veterinarian");

        var customerUser = await EnsureUserAsync(
            userManager,
            email: "musteri@vetclinic.com",
            fullName: "Ahmet Demir",
            password: "User123!",
            role: "Customer");

        var clinic = await context.Clinics.FirstOrDefaultAsync();
        if (clinic == null)
        {
            clinic = new Clinic
            {
                Name = "Dolphin Hayvan Kliniği",
                Address = "Fatih Sultan Mehmet Bulvarı No: 84, Nilüfer / Bursa",
                Phone = "+90 224 452 16 16",
                OpeningTime = new TimeOnly(9, 0),
                ClosingTime = new TimeOnly(18, 0)
            };

            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();
        }
        else
        {
            var clinicChanged = false;
            if (clinic.Name == "Pati Sağlık Veteriner Kliniği")
            {
                clinic.Name = "Dolphin Hayvan Kliniği";
                clinicChanged = true;
            }

            if (clinic.Address == "Bağdat Caddesi No: 142, Kadıköy, İstanbul")
            {
                clinic.Address = "Fatih Sultan Mehmet Bulvarı No: 84, Nilüfer / Bursa";
                clinic.Phone = "+90 224 452 16 16";
                clinicChanged = true;
            }

            if (clinicChanged)
            {
                await context.SaveChangesAsync();
            }
        }

        if (!await context.Services.AnyAsync())
        {
            var services = new List<Service>
            {
                new Service
                {
                    Name = "Genel Muayene",
                    Description = "Kapsamlı fiziksel muayene, ateş ölçümü ve genel sağlık değerlendirmesi.",
                    DurationMinutes = 30,
                    Price = 750.00m,
                    ClinicId = clinic.Id
                },
                new Service
                {
                    Name = "Aşı Uygulaması",
                    Description = "Kuduz, karma, lösemi ve iç-dış parazit aşı uygulamaları.",
                    DurationMinutes = 20,
                    Price = 600.00m,
                    ClinicId = clinic.Id
                },
                new Service
                {
                    Name = "Kısırlaştırma",
                    Description = "Anestezi altında steril ameliyathane ortamında kısırlaştırma operasyonu.",
                    DurationMinutes = 90,
                    Price = 3500.00m,
                    ClinicId = clinic.Id
                },
                new Service
                {
                    Name = "Tırnak ve Bakım",
                    Description = "Tırnak kesimi, kulak temizliği ve genel hijyen bakımı.",
                    DurationMinutes = 25,
                    Price = 400.00m,
                    ClinicId = clinic.Id
                }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();
        }

        var allServices = await context.Services
            .Where(s => s.ClinicId == clinic.Id)
            .ToListAsync();

        var genelMuayene = allServices.FirstOrDefault(s => s.Name == "Genel Muayene");
        var asiUygulamasi = allServices.FirstOrDefault(s => s.Name == "Aşı Uygulaması");
        var kisirlastirma = allServices.FirstOrDefault(s => s.Name == "Kısırlaştırma");
        var tirnakBakim = allServices.FirstOrDefault(s => s.Name == "Tırnak ve Bakım");

        DayOfWeek[] weekdays = new[]
        {
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday
        };

        var existingVets = await context.Veterinarians.ToListAsync();
        var vetChanges = false;

        // Mevcut veritabanında eski hekim isimleri kaldıysa yabancı anahtarları kırmadan sadece adlarını güncelledim.
        foreach (var vet in existingVets)
        {
            if (vet.UserId == drYunusUser.Id || vet.FullName == "Dr. Ayşe Yılmaz")
            {
                if (vet.FullName != "Yunus Emre Kurnalı")
                {
                    vet.FullName = "Yunus Emre Kurnalı";
                    vetChanges = true;
                }
            }
            else if (vet.UserId == drAnilUser.Id || vet.FullName == "Dr. Mehmet Kaya")
            {
                if (vet.FullName != "Anıl Ege Işık")
                {
                    vet.FullName = "Anıl Ege Işık";
                    vetChanges = true;
                }
            }
        }

        if (!existingVets.Any(v => v.UserId == drYunusUser.Id))
        {
            var drYunusServices = new List<Service>();
            if (genelMuayene != null) drYunusServices.Add(genelMuayene);
            if (asiUygulamasi != null) drYunusServices.Add(asiUygulamasi);
            if (tirnakBakim != null) drYunusServices.Add(tirnakBakim);

            context.Veterinarians.Add(new Veterinarian
            {
                FullName = "Yunus Emre Kurnalı",
                Specialty = "İç Hastalıkları ve Aşılama",
                ClinicId = clinic.Id,
                UserId = drYunusUser.Id,
                Services = drYunusServices,
                Availabilities = weekdays.Select(day => new VeterinarianAvailability
                {
                    DayOfWeek = day,
                    StartTime = new TimeOnly(9, 0),
                    EndTime = new TimeOnly(17, 0)
                }).ToList()
            });
            vetChanges = true;
        }

        if (!existingVets.Any(v => v.UserId == drAnilUser.Id))
        {
            var drAnilServices = new List<Service>();
            if (genelMuayene != null) drAnilServices.Add(genelMuayene);
            if (asiUygulamasi != null) drAnilServices.Add(asiUygulamasi);
            if (kisirlastirma != null) drAnilServices.Add(kisirlastirma);

            context.Veterinarians.Add(new Veterinarian
            {
                FullName = "Anıl Ege Işık",
                Specialty = "Cerrahi ve Ortopedi",
                ClinicId = clinic.Id,
                UserId = drAnilUser.Id,
                Services = drAnilServices,
                Availabilities = weekdays.Select(day => new VeterinarianAvailability
                {
                    DayOfWeek = day,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(18, 0)
                }).ToList()
            });
            vetChanges = true;
        }

        if (vetChanges)
        {
            await context.SaveChangesAsync();
        }

        if (!await context.Pets.AnyAsync())
        {
            var pet = new Pet
            {
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "British Shorthair",
                BirthDate = new DateOnly(2023, 5, 14),
                WeightKg = 4.2,
                OwnerId = customerUser.Id,
                VaccinationRecords = new List<VaccinationRecord>
                {
                    new VaccinationRecord
                    {
                        VaccineName = "Karma Aşı (FVRCP)",
                        AdministeredDate = new DateOnly(2026, 6, 15),
                        NextDoseDate = new DateOnly(2027, 6, 15),
                        Notes = "Yıllık rutin karma aşı uygulandı, genel durumu iyi."
                    }
                }
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();
        }

        // Kayıp ilanları sayfası ilk açıldığında boş kalmasın diye başlangıç için iki örnek ilan koydum.
        if (!await context.LostPets.AnyAsync())
        {
            var sampleLostPets = new List<LostPet>
            {
                new LostPet
                {
                    Name = "Tarçın",
                    SpeciesAndBreed = "Kedi - Sarman Tekir",
                    AgeText = "2 Yaşında",
                    LastSeenLocation = "Nilüfer FSM Bulvarı Yürüyüş Yolu, Bursa",
                    DescriptionOrContact = "Boynunda açık mavi çıngıraklı tasması bulunuyor, ismine duyarlıdır. Görenlerin Dolphin Hayvan Kliniği (+90 224 452 16 16) ile iletişime geçmesi rica olunur.",
                    PhotoPath = LostPetService.DefaultPhotoPath,
                    Status = LostPetStatus.Searching,
                    CreatedAt = DateTime.Now.AddDays(-2)
                },
                new LostPet
                {
                    Name = "Çakıl",
                    SpeciesAndBreed = "Köpek - Golden Retriever",
                    AgeText = "4 Yaşında",
                    LastSeenLocation = "Mudanya Sahil Kordonu, Bursa",
                    DescriptionOrContact = "Mikroçip kontrolü sayesinde kliniğimiz aracılığıyla ailesine sağ salim kavuşturulmuştur.",
                    PhotoPath = LostPetService.DefaultPhotoPath,
                    Status = LostPetStatus.Found,
                    CreatedAt = DateTime.Now.AddDays(-6)
                }
            };

            context.LostPets.AddRange(sampleLostPets);
            await context.SaveChangesAsync();
        }
        else
        {
            // Daha önce eklenmiş örnek ilanların konum bilgisini Bursa kliniğimizle uyumlu olacak şekilde düzelttim.
            var existingLostPets = await context.LostPets.ToListAsync();
            var lostPetUpdated = false;
            foreach (var lp in existingLostPets)
            {
                if (lp.LastSeenLocation == "Kadıköy Moda Sahili Yürüyüş Yolu")
                {
                    lp.LastSeenLocation = "Nilüfer FSM Bulvarı Yürüyüş Yolu, Bursa";
                    lp.DescriptionOrContact = "Boynunda açık mavi çıngıraklı tasması bulunuyor, ismine duyarlıdır. Görenlerin Dolphin Hayvan Kliniği (+90 224 452 16 16) ile iletişime geçmesi rica olunur.";
                    lostPetUpdated = true;
                }
                else if (lp.LastSeenLocation == "Fenerbahçe Parkı Girişi")
                {
                    lp.LastSeenLocation = "Mudanya Sahil Kordonu, Bursa";
                    lostPetUpdated = true;
                }
            }

            if (lostPetUpdated)
            {
                await context.SaveChangesAsync();
            }
        }
    }

    private static async Task UpgradeLegacyVetUserAsync(
        UserManager<ApplicationUser> userManager,
        string oldEmail,
        string newEmail,
        string newFullName)
    {
        var oldUser = await userManager.FindByEmailAsync(oldEmail);
        if (oldUser == null)
        {
            return;
        }

        var existingNewUser = await userManager.FindByEmailAsync(newEmail);
        if (existingNewUser != null)
        {
            return;
        }

        oldUser.FullName = newFullName;
        oldUser.Email = newEmail;
        oldUser.NormalizedEmail = userManager.NormalizeEmail(newEmail);
        oldUser.UserName = newEmail;
        oldUser.NormalizedUserName = userManager.NormalizeName(newEmail);
        oldUser.EmailConfirmed = true;

        await userManager.UpdateAsync(oldUser);
    }

    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {errors}");
            }
        }
        else if (user.FullName != fullName)
        {
            user.FullName = fullName;
            await userManager.UpdateAsync(user);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Kullanıcıya rol atanamadı ({email} -> {role}): {errors}");
            }
        }

        return user;
    }
}
