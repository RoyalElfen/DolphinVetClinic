using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class LostPetService : ILostPetService
{
    public const string DefaultPhotoPath = "/images/default-lost-pet.svg";

    private readonly ApplicationDbContext _context;

    public LostPetService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<LostPet>> GetLostPetsAsync(LostPetStatus? status = null)
    {
        var query = _context.LostPets
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(lp => lp.Status == status.Value);
        }

        // Listede önce hala aranan hayvanlar üstte çıksın, sonra tarihe göre yeniler gelsin diye bu şekilde sıraladım.
        return await query
            .OrderBy(lp => lp.Status)
            .ThenByDescending(lp => lp.CreatedAt)
            .ToListAsync();
    }

    public async Task<LostPet?> GetLostPetByIdAsync(int id)
    {
        return await _context.LostPets
            .AsNoTracking()
            .FirstOrDefaultAsync(lp => lp.Id == id);
    }

    public async Task<ServiceResult<LostPet>> CreateLostPetAsync(LostPet lostPet)
    {
        lostPet.Name = lostPet.Name.Trim();
        lostPet.SpeciesAndBreed = lostPet.SpeciesAndBreed.Trim();
        lostPet.AgeText = lostPet.AgeText.Trim();
        lostPet.LastSeenLocation = lostPet.LastSeenLocation.Trim();
        lostPet.DescriptionOrContact = lostPet.DescriptionOrContact.Trim();
        lostPet.PhotoPath = string.IsNullOrWhiteSpace(lostPet.PhotoPath)
            ? DefaultPhotoPath
            : lostPet.PhotoPath.Trim();
        lostPet.CreatedAt = DateTime.Now;

        _context.LostPets.Add(lostPet);
        await _context.SaveChangesAsync();

        return ServiceResult<LostPet>.Ok(lostPet, "Kayıp ilanı başarıyla oluşturuldu.");
    }

    public async Task<ServiceResult<LostPet>> UpdateLostPetAsync(LostPet lostPet)
    {
        var existing = await _context.LostPets.FindAsync(lostPet.Id);
        if (existing == null)
        {
            return ServiceResult<LostPet>.Fail("Düzenlenecek kayıp ilanı bulunamadı.");
        }

        existing.Name = lostPet.Name.Trim();
        existing.SpeciesAndBreed = lostPet.SpeciesAndBreed.Trim();
        existing.AgeText = lostPet.AgeText.Trim();
        existing.LastSeenLocation = lostPet.LastSeenLocation.Trim();
        existing.DescriptionOrContact = lostPet.DescriptionOrContact.Trim();
        existing.Status = lostPet.Status;
        existing.PhotoPath = string.IsNullOrWhiteSpace(lostPet.PhotoPath)
            ? DefaultPhotoPath
            : lostPet.PhotoPath.Trim();

        await _context.SaveChangesAsync();
        return ServiceResult<LostPet>.Ok(existing, "Kayıp ilanı başarıyla güncellendi.");
    }

    public async Task<ServiceResult> UpdateStatusAsync(int id, LostPetStatus newStatus)
    {
        var existing = await _context.LostPets.FindAsync(id);
        if (existing == null)
        {
            return ServiceResult.Fail("Kayıp ilanı bulunamadı.");
        }

        existing.Status = newStatus;
        await _context.SaveChangesAsync();

        var statusLabel = newStatus == LostPetStatus.Found ? "Bulundu" : "Aranıyor";
        return ServiceResult.Ok($"Kayıp ilanı durumu '{statusLabel}' olarak güncellendi.");
    }

    public async Task<ServiceResult> DeleteLostPetAsync(int id)
    {
        var existing = await _context.LostPets.FindAsync(id);
        if (existing == null)
        {
            return ServiceResult.Fail("Silinecek kayıp ilanı bulunamadı.");
        }

        _context.LostPets.Remove(existing);
        await _context.SaveChangesAsync();

        return ServiceResult.Ok("Kayıp ilanı başarıyla silindi.");
    }
}
