using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{   
    [Authorize(Roles = "Admin")]
    public class VeterinerlerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerlerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Veterinerler
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.Veterinerler.Include(v => v.Kullanici);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: Veterinerler/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler
    .Include(v => v.Kullanici)
    .Include(v => v.Hizmetler)
    .FirstOrDefaultAsync(v => v.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }

        // GET: Veterinerler/Create
        public IActionResult Create()
        {
            ViewBag.HizmetSecenekleri = new MultiSelectList(
    _context.Hizmetler.OrderBy(h => h.Ad), "Id", "Ad");
            ViewData["KullaniciId"] = new SelectList(_context.Users, "Id", "Email");
            return View();
        }

        // POST: Veterinerler/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Create(
    [Bind("AdSoyad,UzmanlikAlanlari,KullaniciId")] Veteriner veteriner,
    int[] secilenHizmetler,
    [FromServices] UserManager<IdentityUser> kullaniciYoneticisi)
{
    veteriner.AdSoyad = veteriner.AdSoyad?.Trim() ?? string.Empty;
    veteriner.UzmanlikAlanlari = veteriner.UzmanlikAlanlari?.Trim() ?? string.Empty;

    var hizmetIdleri = secilenHizmetler.Distinct().ToArray();
    var hizmetler = await _context.Hizmetler
        .Where(h => hizmetIdleri.Contains(h.Id))
        .ToListAsync();

    if (hizmetIdleri.Length == 0 || hizmetler.Count != hizmetIdleri.Length)
    {
        ModelState.AddModelError("", "Listeden en az bir geçerli hizmet seçiniz.");
    }

    var hesap = string.IsNullOrWhiteSpace(veteriner.KullaniciId)
        ? null
        : await kullaniciYoneticisi.FindByIdAsync(veteriner.KullaniciId);

    if (hesap == null || await kullaniciYoneticisi.IsInRoleAsync(hesap, "Admin"))
    {
        ModelState.AddModelError("", "Hekim için geçerli bir kullanıcı hesabı seçiniz.");
    }
    else if (await _context.Veterinerler.AnyAsync(v => v.KullaniciId == hesap.Id))
    {
        ModelState.AddModelError("", "Bu hesaba bağlı bir veteriner profili zaten var.");
    }

    if (ModelState.IsValid && hesap != null)
    {
        using var islem = await _context.Database.BeginTransactionAsync();

        veteriner.Hizmetler = hizmetler;
        _context.Veterinerler.Add(veteriner);
        await _context.SaveChangesAsync();

        if (!await kullaniciYoneticisi.IsInRoleAsync(hesap, "Veteriner"))
        {
            var sonuc = await kullaniciYoneticisi.AddToRoleAsync(hesap, "Veteriner");

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError("", hata.Description);
            }
        }

        if (ModelState.IsValid)
        {
            await islem.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        await islem.RollbackAsync();
    }

    ViewData["KullaniciId"] = new SelectList(
        _context.Users.OrderBy(k => k.Email), "Id", "Email", veteriner.KullaniciId);

    ViewBag.HizmetSecenekleri = new MultiSelectList(
        _context.Hizmetler.OrderBy(h => h.Ad), "Id", "Ad", hizmetIdleri);

    return View(veteriner);
}
      // GET: Veterinerler/Edit/5
public async Task<IActionResult> Edit(int? id)
{
    var veteriner = await _context.Veterinerler
        .Include(v => v.Kullanici)
        .Include(v => v.Hizmetler)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veteriner == null)
        return NotFound();

    ViewBag.HizmetSecenekleri = new MultiSelectList(
        _context.Hizmetler.OrderBy(h => h.Ad),
        "Id", "Ad", veteriner.Hizmetler.Select(h => h.Id));

    return View(veteriner);
}

// POST: Veterinerler/Edit/5
[HttpPost]
[ValidateAntiForgeryToken]
public async Task<IActionResult> Edit(int id, int[] secilenHizmetler)
{
    var veteriner = await _context.Veterinerler
        .Include(v => v.Kullanici)
        .Include(v => v.Hizmetler)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veteriner == null)
        return NotFound();

    await TryUpdateModelAsync(veteriner, "",
        v => v.AdSoyad, v => v.UzmanlikAlanlari);

    veteriner.AdSoyad = veteriner.AdSoyad?.Trim() ?? string.Empty;
    veteriner.UzmanlikAlanlari = veteriner.UzmanlikAlanlari?.Trim() ?? string.Empty;

    var hizmetIdleri = secilenHizmetler.Distinct().ToArray();
    var hizmetler = await _context.Hizmetler
        .Where(h => hizmetIdleri.Contains(h.Id))
        .ToListAsync();

    if (hizmetIdleri.Length == 0 || hizmetler.Count != hizmetIdleri.Length)
        ModelState.AddModelError("", "Listeden en az bir geçerli hizmet seçiniz.");

    if (ModelState.IsValid)
    {
        veteriner.Hizmetler.Clear();
        foreach (var hizmet in hizmetler)
            veteriner.Hizmetler.Add(hizmet);

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = veteriner.Id });
    }

    ViewBag.HizmetSecenekleri = new MultiSelectList(
        _context.Hizmetler.OrderBy(h => h.Ad),
        "Id", "Ad", hizmetIdleri);

    return View(veteriner);
}

        // GET: Veterinerler/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veteriner == null)
            {
                return NotFound();
            }

            return View(veteriner);
        }

        // POST: Veterinerler/Delete/5
       [HttpPost, ActionName("Delete")]
[ValidateAntiForgeryToken]
public async Task<IActionResult> DeleteConfirmed(
    int id,
    [FromServices] UserManager<IdentityUser> kullaniciYoneticisi)
{
    using var islem = await _context.Database.BeginTransactionAsync();

    var veteriner = await _context.Veterinerler
        .Include(v => v.Kullanici)
        .FirstOrDefaultAsync(v => v.Id == id);

    if (veteriner == null)
        return NotFound();

    if (await _context.Randevular
    .AnyAsync(r => r.VeterinerId == id))
{
    await islem.RollbackAsync();

    TempData["SilmeUyarisi"] =
        "Bu veteriner hekime ait randevu kayıtları bulunduğu için silme işlemi gerçekleştirilemedi.";

    return RedirectToAction(nameof(Index));
}
    var hesap = veteriner.Kullanici;

    if (hesap != null && await kullaniciYoneticisi.IsInRoleAsync(hesap, "Veteriner"))
    {
        var sonuc = await kullaniciYoneticisi.RemoveFromRoleAsync(hesap, "Veteriner");

        if (!sonuc.Succeeded)
        {
            await islem.RollbackAsync();
            return Conflict("Veteriner rolü kaldırılamadı. Hekim profili silinmedi.");
        }
    }

    _context.Veterinerler.Remove(veteriner);
    await _context.SaveChangesAsync();
    await islem.CommitAsync();

    return RedirectToAction(nameof(Index));
}

        private bool VeterinerExists(int id)
        {
            return _context.Veterinerler.Any(e => e.Id == id);
        }
    }
}
