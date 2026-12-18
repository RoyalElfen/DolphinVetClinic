using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetClinicSystem.Models;

namespace VetClinicSystem.ViewModels;

public class LostPetIndexViewModel
{
    public List<LostPet> LostPets { get; set; } = new List<LostPet>();
    public LostPetStatus? SelectedStatus { get; set; }
    public bool IsAdmin { get; set; }
}

public class LostPetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür ve cins bilgisi zorunludur.")]
    [StringLength(150, ErrorMessage = "Tür/Cins en fazla 150 karakter olabilir.")]
    [Display(Name = "Tür / Cins")]
    public string SpeciesAndBreed { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yaş bilgisi zorunludur.")]
    [StringLength(50, ErrorMessage = "Yaş bilgisi en fazla 50 karakter olabilir.")]
    [Display(Name = "Yaş")]
    public string AgeText { get; set; } = string.Empty;

    [Required(ErrorMessage = "Kaybolduğu yer bilgisi zorunludur.")]
    [StringLength(200, ErrorMessage = "Kaybolduğu yer en fazla 200 karakter olabilir.")]
    [Display(Name = "Kaybolduğu Yer")]
    public string LastSeenLocation { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açıklama ve iletişim notu zorunludur.")]
    [StringLength(1500, ErrorMessage = "Açıklama/İletişim notu en fazla 1500 karakter olabilir.")]
    [Display(Name = "Açıklama / İletişim Notu")]
    public string DescriptionOrContact { get; set; } = string.Empty;

    [Required(ErrorMessage = "Durum seçimi zorunludur.")]
    [Display(Name = "İlan Durumu")]
    public LostPetStatus Status { get; set; } = LostPetStatus.Searching;

    [ValidateNever]
    public string? ExistingPhotoPath { get; set; }

    [Display(Name = "Fotoğraf (Opsiyonel)")]
    public IFormFile? PhotoFile { get; set; }
}
