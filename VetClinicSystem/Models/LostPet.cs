using System.ComponentModel.DataAnnotations;

namespace VetClinicSystem.Models;

public class LostPet
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(150)]
    public string SpeciesAndBreed { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string AgeText { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string LastSeenLocation { get; set; } = string.Empty;

    [Required]
    [StringLength(1500)]
    public string DescriptionOrContact { get; set; } = string.Empty;

    [StringLength(500)]
    public string? PhotoPath { get; set; }

    [Required]
    public LostPetStatus Status { get; set; } = LostPetStatus.Searching;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
