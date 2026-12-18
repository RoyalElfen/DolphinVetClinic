using VetClinicSystem.DTOs;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public interface ILostPetService
{
    Task<List<LostPet>> GetLostPetsAsync(LostPetStatus? status = null);
    Task<LostPet?> GetLostPetByIdAsync(int id);
    Task<ServiceResult<LostPet>> CreateLostPetAsync(LostPet lostPet);
    Task<ServiceResult<LostPet>> UpdateLostPetAsync(LostPet lostPet);
    Task<ServiceResult> UpdateStatusAsync(int id, LostPetStatus newStatus);
    Task<ServiceResult> DeleteLostPetAsync(int id);
}
