using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly SignInManager<IdentityUser> _oturumYoneticisi;

    public ChangePasswordModel(
        UserManager<IdentityUser> kullaniciYoneticisi,
        SignInManager<IdentityUser> oturumYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _oturumYoneticisi = oturumYoneticisi;
    }

    [BindProperty]
    [Required(ErrorMessage = "Mevcut parolanızı giriniz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mevcut parola")]
    public string MevcutParola { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Yeni parolanızı giriniz.")]
    [StringLength(100, MinimumLength = 6,
        ErrorMessage = "Parola 6 ile 100 karakter arasında olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni parola")]
    public string YeniParola { get; set; } = string.Empty;

    [BindProperty]
    [Required(ErrorMessage = "Yeni parolanızı tekrar giriniz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Yeni parola tekrarı")]
    [Compare(nameof(YeniParola),
        ErrorMessage = "Yeni parolalar eşleşmiyor.")]
    public string YeniParolaTekrar { get; set; } = string.Empty;

    [TempData]
    public string? BasariMesaji { get; set; }

    // Parola değiştirme sayfasını açar.
    public IActionResult OnGet()
    {
        return Page();
    }

    // Kullanıcının parolasını değiştirir.
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);

        if (kullanici == null)
            return Challenge();

        if (MevcutParola == YeniParola)
        {
            ModelState.AddModelError(nameof(YeniParola),
                "Yeni parola mevcut paroladan farklı olmalıdır.");

            return Page();
        }

        var sonuc = await _kullaniciYoneticisi.ChangePasswordAsync(
            kullanici, MevcutParola, YeniParola);

        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                var mesaj = hata.Code switch
                {
                    "PasswordMismatch" =>
                        "Mevcut parolanız yanlış.",

                    "PasswordTooShort" =>
                        "Yeni parola en az 6 karakter olmalıdır.",

                    "PasswordRequiresDigit" =>
                        "Parola en az bir rakam içermelidir.",

                    "PasswordRequiresUpper" =>
                        "Parola en az bir büyük harf içermelidir.",

                    "PasswordRequiresLower" =>
                        "Parola en az bir küçük harf içermelidir.",

                    "PasswordRequiresNonAlphanumeric" =>
                        "Parola en az bir özel karakter içermelidir.",

                    _ => "Parola değiştirilemedi. Lütfen tekrar deneyiniz."
                };

                ModelState.AddModelError(string.Empty, mesaj);
            }

            return Page();
        }

        await _oturumYoneticisi.RefreshSignInAsync(kullanici);

        BasariMesaji = "Parolanız başarıyla değiştirildi.";

        return RedirectToPage("./Index");
    }
}