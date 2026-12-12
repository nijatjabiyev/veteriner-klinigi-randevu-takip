using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using VeterinerKlinigi.Web.Filters;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Services;
using VeterinerKlinigi.Web.ViewModels;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = "Üye")]
[TypeFilter(typeof(FormDogrulamaFiltresi))]
public class RandevularController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;
    private readonly RandevuService _randevuService;

    public RandevularController(
        ApplicationDbContext context,
        UserManager<IdentityUser> kullaniciYoneticisi,
        RandevuService randevuService)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
        _randevuService = randevuService;
    }

    private async Task ListeleriDoldurAsync(
        RandevuFormViewModel model, string sahipId)
    {
        model.Hayvanlar = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = h.Ad + " (" + h.Tur + ")"
            })
            .ToListAsync();

        model.Hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new SelectListItem
            {
                Value = h.Id.ToString(),
                Text = h.Ad
            })
            .ToListAsync();

        if (model.HizmetId.HasValue)
        {
            model.Veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Where(v => v.Hizmetler.Any(
                    h => h.Id == model.HizmetId.Value))
                .OrderBy(v => v.AdSoyad)
                .Select(v => new SelectListItem
                {
                    Value = v.Id.ToString(),
                    Text = v.AdSoyad
                })
                .ToListAsync();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Olustur()
    {
        var sahipId = _kullaniciYoneticisi.GetUserId(User);

        if (sahipId == null)
            return Challenge();

        var model = new RandevuFormViewModel();

        await ListeleriDoldurAsync(model, sahipId);

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerleriGetir(int hizmetId)
    {
        if (hizmetId <= 0)
            return BadRequest();

        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new
            {
                id = v.Id,
                adSoyad = v.AdSoyad
            })
            .ToListAsync();

        return Json(veterinerler);
    }
    [HttpGet]
public async Task<IActionResult> UygunSaatler(
    int veterinerId,
    int hizmetId,
    DateOnly tarih,
    int? mevcutRandevuId = null)
{
    if (!ModelState.IsValid ||
        veterinerId <= 0 ||
        hizmetId <= 0 ||
        tarih == default)
    {
        return BadRequest();
    }

    if (mevcutRandevuId.HasValue)
    {
        var sahipId = _kullaniciYoneticisi.GetUserId(User);

        if (sahipId == null)
            return Challenge();

        var randevuVar = await _context.Randevular
            .AnyAsync(r =>
                r.Id == mevcutRandevuId.Value &&
                r.EvcilHayvan != null &&
                r.EvcilHayvan.SahipId == sahipId &&
                r.Durum == RandevuDurumu.Bekliyor &&
                r.BaslangicZamani > DateTime.Now);

        if (!randevuVar)
            return NotFound();
    }

    var saatler = await _randevuService
        .UygunSaatleriGetirAsync(
            veterinerId,
            hizmetId,
            tarih,
            mevcutRandevuId);

    return Json(
        saatler.Select(s => s.ToString("HH:mm")));
}
    [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Olustur(
    [Bind("EvcilHayvanId,HizmetId,VeterinerId,Tarih,Saat")]
    RandevuFormViewModel model)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    if (!ModelState.IsValid)
    {
        await ListeleriDoldurAsync(model, sahipId);
        return View(model);
    }

    var hata = await _randevuService.RandevuOlusturAsync(
        sahipId,
        model.EvcilHayvanId!.Value,
        model.VeterinerId!.Value,
        model.HizmetId!.Value,
        model.Tarih!.Value,
        model.Saat!.Value);

    if (hata != null)
    {
        ModelState.AddModelError("", hata);

        await ListeleriDoldurAsync(model, sahipId);

        return View(model);
    }

    TempData["BasariMesaji"] =
        "Randevunuz başarıyla oluşturuldu. Onay bekliyor.";

    return RedirectToAction(nameof(Index));
}
[HttpGet]
public async Task<IActionResult> Index()
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var randevular = await _context.Randevular
        .AsNoTracking()
        .Include(r => r.EvcilHayvan)
        .Include(r => r.Veteriner)
        .Include(r => r.Hizmet)
        .Where(r => r.EvcilHayvan != null &&
                    r.EvcilHayvan.SahipId == sahipId)
        .OrderByDescending(r => r.BaslangicZamani)
        .ToListAsync();

    return View(randevular);
}
[HttpGet]
public async Task<IActionResult> Detay(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var randevu = await _context.Randevular
        .AsNoTracking()
        .Include(r => r.EvcilHayvan)
        .Include(r => r.Veteriner)
        .Include(r => r.Hizmet)
        .FirstOrDefaultAsync(r =>
            r.Id == id &&
            r.EvcilHayvan != null &&
            r.EvcilHayvan.SahipId == sahipId);

    if (randevu == null)
        return NotFound();

    return View(randevu);
}
[HttpGet]
public async Task<IActionResult> Duzenle(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var randevu = await _context.Randevular
        .AsNoTracking()
        .FirstOrDefaultAsync(r =>
            r.Id == id &&
            r.EvcilHayvan != null &&
            r.EvcilHayvan.SahipId == sahipId);

    if (randevu == null)
        return NotFound();

    if (randevu.Durum != RandevuDurumu.Bekliyor ||
        randevu.BaslangicZamani <= DateTime.Now)
    {
        TempData["HataMesaji"] =
            "Yalnızca gelecekteki bekleyen randevular düzenlenebilir.";

        return RedirectToAction(nameof(Index));
    }

    var model = new RandevuFormViewModel
    {
        Id = randevu.Id,
        EvcilHayvanId = randevu.EvcilHayvanId,
        HizmetId = randevu.HizmetId,
        VeterinerId = randevu.VeterinerId,

        Tarih = DateOnly.FromDateTime(
            randevu.BaslangicZamani),

        Saat = TimeOnly.FromDateTime(
            randevu.BaslangicZamani)
    };

    await ListeleriDoldurAsync(model, sahipId);

    return View("Olustur", model);
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Duzenle(
    [FromRoute] int id,
    [Bind("EvcilHayvanId,HizmetId,VeterinerId,Tarih,Saat")]
    RandevuFormViewModel model)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var randevuVar = await _context.Randevular
        .AnyAsync(r =>
            r.Id == id &&
            r.EvcilHayvan != null &&
            r.EvcilHayvan.SahipId == sahipId);

    if (!randevuVar)
        return NotFound();

    model.Id = id;

    if (!ModelState.IsValid)
    {
        await ListeleriDoldurAsync(model, sahipId);

        return View("Olustur", model);
    }

    var hata = await _randevuService.RandevuDuzenleAsync(
        id,
        sahipId,
        model.EvcilHayvanId!.Value,
        model.VeterinerId!.Value,
        model.HizmetId!.Value,
        model.Tarih!.Value,
        model.Saat!.Value);

    if (hata != null)
    {
        ModelState.AddModelError("", hata);

        await ListeleriDoldurAsync(model, sahipId);

        return View("Olustur", model);
    }

    TempData["BasariMesaji"] =
        "Randevunuz başarıyla güncellendi.";

    return RedirectToAction(nameof(Index));
}
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Iptal(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var basarili = await _randevuService
        .RandevuIptalAsync(id, sahipId);

    if (!basarili)
    {
        TempData["HataMesaji"] =
            "Randevu bulunamadı veya iptal edilemez.";

        return RedirectToAction(nameof(Index));
    }

    TempData["BasariMesaji"] =
        "Randevunuz başarıyla iptal edildi.";

    return RedirectToAction(nameof(Index));
}

[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Sil(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);

    if (sahipId == null)
        return Challenge();

    var basarili = await _randevuService
        .RandevuSilAsync(id, sahipId);

    if (!basarili)
    {
        TempData["HataMesaji"] =
            "Randevu bulunamadı veya silinemez.";

        return RedirectToAction(nameof(Index));
    }

    TempData["BasariMesaji"] =
        "Randevu kaydı başarıyla silindi.";

    return RedirectToAction(nameof(Index));
}
}