using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using VeterinerKlinigi.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[Authorize(Roles = "Üye")]
public class HayvanlarimController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;

    public HayvanlarimController(
        ApplicationDbContext context,
        UserManager<IdentityUser> kullaniciYoneticisi)
    {
        _context = context;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    public async Task<IActionResult> Index()
    {
        var sahipId = _kullaniciYoneticisi.GetUserId(User);
        if (sahipId == null)
            return Challenge();

        var hayvanlar = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Where(h => h.SahipId == sahipId)
            .OrderBy(h => h.Ad)
            .ThenBy(h => h.Id)
            .ToListAsync();

        return View(hayvanlar);
    }
     [HttpGet]
public IActionResult Ekle()
{
    return View(new EvcilHayvan());
}

[HttpPost, ActionName("Ekle")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> EkleKaydet()
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = new EvcilHayvan { SahipId = sahipId };

    await TryUpdateModelAsync(hayvan, "",
        h => h.Ad, h => h.Tur, h => h.Irk, h => h.DogumTarihi, h => h.Kilo);

    hayvan.Ad = hayvan.Ad?.Trim() ?? string.Empty;
    hayvan.Tur = hayvan.Tur?.Trim() ?? string.Empty;
    hayvan.Irk = hayvan.Irk?.Trim() ?? string.Empty;

    if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        ModelState.AddModelError(nameof(hayvan.DogumTarihi),
            "Doğum tarihi bugünden sonra olamaz.");

    if (!ModelState.IsValid)
        return View(hayvan);

    _context.EvcilHayvanlar.Add(hayvan);
    await _context.SaveChangesAsync();
    return RedirectToAction(nameof(Index));
}
[HttpGet]
public async Task<IActionResult> Duzenle(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .AsNoTracking()
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    return View(hayvan);
}

[HttpPost, ActionName("Duzenle")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DuzenleKaydet(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    await TryUpdateModelAsync(hayvan, "",
        h => h.Ad, h => h.Tur, h => h.Irk, h => h.DogumTarihi, h => h.Kilo);

    hayvan.Ad = hayvan.Ad?.Trim() ?? string.Empty;
    hayvan.Tur = hayvan.Tur?.Trim() ?? string.Empty;
    hayvan.Irk = hayvan.Irk?.Trim() ?? string.Empty;

    if (hayvan.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
    {
        ModelState.AddModelError(nameof(hayvan.DogumTarihi),
            "Doğum tarihi bugünden sonra olamaz.");
    }

    if (!ModelState.IsValid)
        return View("Duzenle", hayvan);

    await _context.SaveChangesAsync();
    return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
}
[HttpGet]
public async Task<IActionResult> Sil(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .AsNoTracking()
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    return View(hayvan);
}

[HttpPost, ActionName("Sil")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> SilOnayla(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    if (await _context.Randevular
    .AnyAsync(r => r.EvcilHayvanId == id))
{
    TempData["SilmeUyarisi"] =
        "Bu evcil hayvana ait randevu kayıtları bulunduğu için silme işlemi gerçekleştirilemedi.";

    return RedirectToAction(nameof(Index));
}
    _context.EvcilHayvanlar.Remove(hayvan);
    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Index));
}
[HttpGet]
public async Task<IActionResult> AsiEkle(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .AsNoTracking()
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    var kayit = new AsiKaydi
    {
        EvcilHayvanId = hayvan.Id,
        EvcilHayvan = hayvan
    };

    return View(kayit);
}

[HttpPost, ActionName("AsiEkle")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AsiEkleKaydet(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    var kayit = new AsiKaydi { EvcilHayvanId = hayvan.Id };

    await TryUpdateModelAsync(kayit, "",
        a => a.AsiAdi, a => a.YapildigiTarih, a => a.SonrakiDozTarihi);

    kayit.AsiAdi = kayit.AsiAdi?.Trim() ?? string.Empty;

    if (kayit.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
    {
        ModelState.AddModelError(nameof(kayit.YapildigiTarih),
            "Aşının yapıldığı tarih bugünden sonra olamaz.");
    }

    if (kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
    {
        ModelState.AddModelError(nameof(kayit.SonrakiDozTarihi),
            "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
    }

    if (!ModelState.IsValid)
    {
        kayit.EvcilHayvan = hayvan;
        return View("AsiEkle", kayit);
    }

    _context.AsiKayitlari.Add(kayit);
    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Detay), new { id = hayvan.Id });
}
[HttpGet]
public async Task<IActionResult> AsiDuzenle(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var kayit = await _context.AsiKayitlari
        .AsNoTracking()
        .Include(a => a.EvcilHayvan)
        .FirstOrDefaultAsync(a => a.Id == id &&
            a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId);

    if (kayit == null)
        return NotFound();

    return View(kayit);
}

[HttpPost, ActionName("AsiDuzenle")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AsiDuzenleKaydet(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var kayit = await _context.AsiKayitlari
        .Include(a => a.EvcilHayvan)
        .FirstOrDefaultAsync(a => a.Id == id &&
            a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId);

    if (kayit == null)
        return NotFound();

    await TryUpdateModelAsync(kayit, "",
        a => a.AsiAdi, a => a.YapildigiTarih, a => a.SonrakiDozTarihi);

    kayit.AsiAdi = kayit.AsiAdi?.Trim() ?? string.Empty;

    if (kayit.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
    {
        ModelState.AddModelError(nameof(kayit.YapildigiTarih),
            "Aşının yapıldığı tarih bugünden sonra olamaz.");
    }

    if (kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
    {
        ModelState.AddModelError(nameof(kayit.SonrakiDozTarihi),
            "Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.");
    }

    if (!ModelState.IsValid)
        return View("AsiDuzenle", kayit);

    await _context.SaveChangesAsync();
    return RedirectToAction(nameof(Detay), new { id = kayit.EvcilHayvanId });
}
[HttpGet]
public async Task<IActionResult> AsiSil(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var kayit = await _context.AsiKayitlari
        .AsNoTracking()
        .Include(a => a.EvcilHayvan)
        .FirstOrDefaultAsync(a => a.Id == id &&
            a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId);

    if (kayit == null)
        return NotFound();

    return View(kayit);
}

[HttpPost, ActionName("AsiSil")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> AsiSilOnayla(int id)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var kayit = await _context.AsiKayitlari
        .FirstOrDefaultAsync(a => a.Id == id &&
            a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId);

    if (kayit == null)
        return NotFound();

    var hayvanId = kayit.EvcilHayvanId;
    _context.AsiKayitlari.Remove(kayit);
    await _context.SaveChangesAsync();

    return RedirectToAction(nameof(Detay), new { id = hayvanId });
}
    [HttpGet]
public async Task<IActionResult> Detay(int id, [FromServices] AsiService asiService)
{
    var sahipId = _kullaniciYoneticisi.GetUserId(User);
    if (sahipId == null)
        return Challenge();

    var hayvan = await _context.EvcilHayvanlar
        .AsNoTracking()
        .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == sahipId);

    if (hayvan == null)
        return NotFound();

    hayvan.AsiKayitlari = await asiService.HayvanAsilariniGetirAsync(sahipId, id);
    return View(hayvan);
}
}