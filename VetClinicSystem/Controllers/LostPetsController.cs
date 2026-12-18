using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Models;
using VetClinicSystem.Services;
using VetClinicSystem.ViewModels;

namespace VetClinicSystem.Controllers;

// Kayıp ilanlarını üye olmayanlar da görebilsin diye sınıf başına Authorize koymadım, sadece yönetim aksiyonlarını Admin'e kapattım.
public class LostPetsController : Controller
{
    private static readonly string[] AllowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxPhotoSizeBytes = 2 * 1024 * 1024;
    private const string LostPetImagesUrlPrefix = "/images/lost-pets/";

    private readonly ILostPetService _lostPetService;
    private readonly IWebHostEnvironment _environment;

    public LostPetsController(
        ILostPetService lostPetService,
        IWebHostEnvironment environment)
    {
        _lostPetService = lostPetService;
        _environment = environment;
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Index(LostPetStatus? status = null)
    {
        var items = await _lostPetService.GetLostPetsAsync(status);
        var model = new LostPetIndexViewModel
        {
            LostPets = items,
            SelectedStatus = status,
            IsAdmin = User.IsInRole("Admin")
        };

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var item = await _lostPetService.GetLostPetByIdAsync(id);
        if (item == null)
        {
            return NotFound();
        }

        return View(item);
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        var model = new LostPetFormViewModel
        {
            Status = LostPetStatus.Searching
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LostPetFormViewModel model)
    {
        ValidatePhotoFile(model.PhotoFile);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Fotoğraf yüklenmediyse kartlarda boş alan kalmasın diye hazırladığım varsayılan görseli atadım.
        string photoPath = LostPetService.DefaultPhotoPath;
        string? uploadedPhotoPath = null;

        if (model.PhotoFile != null && model.PhotoFile.Length > 0)
        {
            uploadedPhotoPath = await SavePhotoAsync(model.PhotoFile);
            photoPath = uploadedPhotoPath;
        }

        var entity = new LostPet
        {
            Name = model.Name,
            SpeciesAndBreed = model.SpeciesAndBreed,
            AgeText = model.AgeText,
            LastSeenLocation = model.LastSeenLocation,
            DescriptionOrContact = model.DescriptionOrContact,
            PhotoPath = photoPath,
            Status = model.Status
        };

        // Veritabanı kaydı başarısız olursa klasörde boşuna yetim dosya kalmasın diye yüklediğim resmi geri siliyorum.
        var result = await _lostPetService.CreateLostPetAsync(entity);
        if (!result.Success)
        {
            DeleteUploadedPhotoIfExists(uploadedPhotoPath);
            TempData["Error"] = result.Message;
            return View(model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var existing = await _lostPetService.GetLostPetByIdAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        var model = new LostPetFormViewModel
        {
            Id = existing.Id,
            Name = existing.Name,
            SpeciesAndBreed = existing.SpeciesAndBreed,
            AgeText = existing.AgeText,
            LastSeenLocation = existing.LastSeenLocation,
            DescriptionOrContact = existing.DescriptionOrContact,
            Status = existing.Status,
            ExistingPhotoPath = string.IsNullOrWhiteSpace(existing.PhotoPath)
                ? LostPetService.DefaultPhotoPath
                : existing.PhotoPath
        };

        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LostPetFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var existing = await _lostPetService.GetLostPetByIdAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        model.ExistingPhotoPath = string.IsNullOrWhiteSpace(existing.PhotoPath)
            ? LostPetService.DefaultPhotoPath
            : existing.PhotoPath;

        ValidatePhotoFile(model.PhotoFile);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string? newlyUploadedPhotoPath = null;
        var finalPhotoPath = model.ExistingPhotoPath;

        if (model.PhotoFile != null && model.PhotoFile.Length > 0)
        {
            newlyUploadedPhotoPath = await SavePhotoAsync(model.PhotoFile);
            finalPhotoPath = newlyUploadedPhotoPath;
        }

        var updated = new LostPet
        {
            Id = model.Id,
            Name = model.Name,
            SpeciesAndBreed = model.SpeciesAndBreed,
            AgeText = model.AgeText,
            LastSeenLocation = model.LastSeenLocation,
            DescriptionOrContact = model.DescriptionOrContact,
            Status = model.Status,
            PhotoPath = finalPhotoPath
        };

        var result = await _lostPetService.UpdateLostPetAsync(updated);
        if (!result.Success)
        {
            DeleteUploadedPhotoIfExists(newlyUploadedPhotoPath);
            TempData["Error"] = result.Message;
            return View(model);
        }

        if (newlyUploadedPhotoPath != null &&
            !string.Equals(existing.PhotoPath, newlyUploadedPhotoPath, StringComparison.OrdinalIgnoreCase))
        {
            DeleteUploadedPhotoIfExists(existing.PhotoPath);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        int id,
        LostPetStatus newStatus,
        LostPetStatus? returnStatus = null,
        bool returnToDetails = false)
    {
        var result = await _lostPetService.UpdateStatusAsync(id, newStatus);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
        }
        else
        {
            TempData["Success"] = result.Message;
        }

        // Hem liste kartından hem de detay sayfasından durum değiştirilebildiği için geldiği yere geri yönlendirdim.
        if (returnToDetails)
        {
            return RedirectToAction(nameof(Details), new { id });
        }

        return RedirectToAction(nameof(Index), new { status = returnStatus });
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _lostPetService.GetLostPetByIdAsync(id);
        if (existing == null)
        {
            return NotFound();
        }

        var result = await _lostPetService.DeleteLostPetAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        DeleteUploadedPhotoIfExists(existing.PhotoPath);
        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    private void ValidatePhotoFile(IFormFile? photoFile)
    {
        if (photoFile == null || photoFile.Length == 0)
        {
            return;
        }

        var extension = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            ModelState.AddModelError(
                nameof(LostPetFormViewModel.PhotoFile),
                "Yalnızca .jpg, .jpeg, .png ve .webp uzantılı görseller yüklenebilir.");
        }

        if (photoFile.Length > MaxPhotoSizeBytes)
        {
            ModelState.AddModelError(
                nameof(LostPetFormViewModel.PhotoFile),
                "Fotoğraf boyutu en fazla 2 MB olabilir.");
        }
    }

    private async Task<string> SavePhotoAsync(IFormFile photoFile)
    {
        var imagesDir = Path.Combine(_environment.WebRootPath, "images", "lost-pets");
        Directory.CreateDirectory(imagesDir);

        var extension = Path.GetExtension(photoFile.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(imagesDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await photoFile.CopyToAsync(stream);

        return $"{LostPetImagesUrlPrefix}{fileName}";
    }

    private void DeleteUploadedPhotoIfExists(string? photoPath)
    {
        // Sadece sonradan yüklenen ilan fotoğraflarını siliyorum, varsayılan svg görseline dokunmuyorum.
        if (string.IsNullOrWhiteSpace(photoPath) ||
            !photoPath.StartsWith(LostPetImagesUrlPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return;
        }

        var fullPath = Path.Combine(_environment.WebRootPath, "images", "lost-pets", fileName);
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
