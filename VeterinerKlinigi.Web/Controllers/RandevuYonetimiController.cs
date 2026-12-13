using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = "Admin,Veteriner")]
public class RandevuYonetimiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly RandevuService _randevuService;

    public RandevuYonetimiController(
     ApplicationDbContext context,
     UserManager<IdentityUser> kullaniciYoneticisi,
     RandevuService randevuService)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuService = randevuService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (kullaniciId == null)
            return Challenge();

        var sorgu = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        // Veteriner yalnızca kendisine atanmış
        // randevuları görüntüleyebilir.
        if (!User.IsInRole("Admin"))
        {
            sorgu = sorgu.Where(r =>
                r.Veteriner != null &&
                r.Veteriner.KullaniciId == kullaniciId);
        }

        var randevular = await sorgu
            .OrderBy(r => r.Durum != RandevuDurumu.Bekliyor)
            .ThenBy(r => r.BaslangicZamani)
            .ToListAsync();

        return View(randevular);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Onayla(int id)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (kullaniciId == null)
            return Challenge();

        var basarili = await _randevuService.RandevuKararAsync(
            id,
            kullaniciId,
            User.IsInRole("Admin"),
            RandevuDurumu.Onaylandi);

        if (!basarili)
        {
            TempData["HataMesaji"] =
                "Randevu bulunamadı veya onaylanmaya uygun değildir.";

            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] =
            "Randevu başarıyla onaylandı.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reddet(int id)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (kullaniciId == null)
            return Challenge();

        var basarili = await _randevuService.RandevuKararAsync(
            id,
            kullaniciId,
            User.IsInRole("Admin"),
            RandevuDurumu.Reddedildi);

        if (!basarili)
        {
            TempData["HataMesaji"] =
                "Randevu bulunamadı veya reddedilmeye uygun değildir.";

            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] =
            "Randevu reddedildi.";

        return RedirectToAction(nameof(Index));
    }
    // Veterinere ait muayene bilgilerini getir
    private async Task<MuayeneViewModel?> MuayeneBilgisiGetirAsync(
        int id, string kullaniciId)
    {
        var simdi = DateTime.Now;

        return await _context.Randevular
            .AsNoTracking()
            .Where(r =>
                r.Id == id &&
                r.Veteriner != null &&
                r.Veteriner.KullaniciId == kullaniciId &&
                r.EvcilHayvan != null &&
                r.Hizmet != null &&
                r.Durum == RandevuDurumu.Onaylandi &&
                r.BaslangicZamani <= simdi)
            .Select(r => new MuayeneViewModel
            {
                RandevuId = r.Id,
                HayvanAdi = r.EvcilHayvan!.Ad,
                HayvanTuru = r.EvcilHayvan!.Tur,
                HizmetAdi = r.Hizmet!.Ad,
                RandevuTarihi = r.BaslangicZamani,
                MuayeneNotu = r.MuayeneNotu
            })
            .FirstOrDefaultAsync();
    }

    // Muayene formunu aç
    [HttpGet]
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> Muayene(int id)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (kullaniciId == null)
            return Challenge();

        var model = await MuayeneBilgisiGetirAsync(
            id, kullaniciId);

        if (model == null)
        {
            TempData["HataMesaji"] =
                "Randevu bulunamadı veya muayeneye uygun değildir.";

            return RedirectToAction(nameof(Index));
        }

        return View(model);
    }

    // Muayene notunu kaydet ve randevuyu tamamla
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Veteriner")]
    public async Task<IActionResult> Muayene(
        [FromRoute] int id,
        [Bind("MuayeneNotu")] MuayeneViewModel model)
    {
        var kullaniciId = _kullaniciYoneticisi.GetUserId(User);

        if (kullaniciId == null)
            return Challenge();

        var bilgiler = await MuayeneBilgisiGetirAsync(
            id, kullaniciId);

        if (bilgiler == null)
        {
            TempData["HataMesaji"] =
                "Randevu bulunamadı veya muayeneye uygun değildir.";

            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            bilgiler.MuayeneNotu = model.MuayeneNotu;

            return View(bilgiler);
        }

        var basarili = await _randevuService
            .MuayeneTamamlaAsync(
                id,
                kullaniciId,
                model.MuayeneNotu);

        if (!basarili)
        {
            TempData["HataMesaji"] =
                "Muayene tamamlanamadı. Randevu durumunu kontrol ediniz.";

            return RedirectToAction(nameof(Index));
        }

        TempData["BasariMesaji"] =
            "Muayene başarıyla tamamlandı.";

        return RedirectToAction(nameof(Index));
    }
}