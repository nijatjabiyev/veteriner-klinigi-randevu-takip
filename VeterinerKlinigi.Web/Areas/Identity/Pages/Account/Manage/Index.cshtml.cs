using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class IndexModel : PageModel
{
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly SignInManager<IdentityUser> _oturumYoneticisi;

    public IndexModel(
        UserManager<IdentityUser> kullaniciYoneticisi,
        SignInManager<IdentityUser> oturumYoneticisi)
    {
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _oturumYoneticisi = oturumYoneticisi;
    }

    public string Eposta { get; set; } = string.Empty;

    public string Rol { get; set; } = string.Empty;

    [BindProperty]
    [Display(Name = "Telefon numarası")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon numarası en fazla 20 karakter olabilir.")]
    public string? Telefon { get; set; }

    [TempData]
    public string? BasariMesaji { get; set; }

    // Kullanıcının hesap bilgilerini getirir.
    private async Task BilgileriGetirAsync(IdentityUser kullanici)
    {
        Eposta = kullanici.Email ?? string.Empty;

        var roller = await _kullaniciYoneticisi
            .GetRolesAsync(kullanici);

        Rol = string.Join(", ", roller);
    }

    // Hesabım sayfasını açar.
    public async Task<IActionResult> OnGetAsync()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);

        if (kullanici == null)
            return Challenge();

        await BilgileriGetirAsync(kullanici);

        Telefon = kullanici.PhoneNumber;

        return Page();
    }

    // Telefon numarasını günceller.
    public async Task<IActionResult> OnPostAsync()
    {
        var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);

        if (kullanici == null)
            return Challenge();

        await BilgileriGetirAsync(kullanici);

        if (!ModelState.IsValid)
            return Page();

        var sonuc = await _kullaniciYoneticisi
            .SetPhoneNumberAsync(kullanici, Telefon?.Trim());

        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                "Telefon numarası güncellenemedi.");

            return Page();
        }

        // Güncelleme sonrasında kullanıcının oturumunu yeniler.
        await _oturumYoneticisi.RefreshSignInAsync(kullanici);

        BasariMesaji = "Hesap bilgileriniz güncellendi.";

        return RedirectToPage();
    }
}