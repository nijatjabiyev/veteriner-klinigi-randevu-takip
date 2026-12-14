using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class LoginModel(SignInManager<IdentityUser> signInManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string ReturnUrl { get; private set; } = "/";
    public IList<AuthenticationScheme> ExternalLogins { get; private set; } = [];

    public class InputModel
    {
        [Required(ErrorMessage = "E-posta adresinizi giriniz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Parolanızı giriniz.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }
    }

    private async Task FormuHazirlaAsync(string? returnUrl)
    {
        ReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl! : Url.Content("~/")!;
        ExternalLogins = (await signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
    }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
        await FormuHazirlaAsync(returnUrl);
        if (TempData["ErrorMessage"] != null)
            ModelState.AddModelError(string.Empty, "Giriş yapılamadı. Lütfen tekrar deneyin.");
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        await FormuHazirlaAsync(returnUrl);
        if (!ModelState.IsValid)
            return Page();

        var sonuc = await signInManager.PasswordSignInAsync(
            Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: false);

        if (sonuc.Succeeded)
            return LocalRedirect(ReturnUrl);

        if (sonuc.RequiresTwoFactor)
            return RedirectToPage("./LoginWith2fa", new { returnUrl = ReturnUrl, rememberMe = Input.RememberMe });

        if (sonuc.IsLockedOut)
            return RedirectToPage("./Lockout");

        ModelState.AddModelError(string.Empty,
            "Giriş yapılamadı. E-posta adresinizi, parolanızı ve hesap onayınızı kontrol edin.");
        return Page();
    }
}
