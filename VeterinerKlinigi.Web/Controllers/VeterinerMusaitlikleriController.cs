using Microsoft.AspNetCore.Authorization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerMusaitlikleriController : Controller
    {
        private readonly ApplicationDbContext _context;

        public VeterinerMusaitlikleriController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: VeterinerMusaitlikleri
        public async Task<IActionResult> Index()
        {
            var applicationDbContext = _context.VeterinerMusaitlikleri.Include(v => v.Veteriner);
            return View(await applicationDbContext.ToListAsync());
        }

        // GET: VeterinerMusaitlikleri/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veterinerMusaitligi = await _context.VeterinerMusaitlikleri
                .Include(v => v.Veteriner)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veterinerMusaitligi == null)
            {
                return NotFound();
            }

            return View(veterinerMusaitligi);
        }

        // GET: VeterinerMusaitlikleri/Create
        public IActionResult Create()
        {
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad");
            return View();
        }

        // POST: VeterinerMusaitlikleri/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitligi veterinerMusaitligi)
        {
            await MusaitligiKontrolEtAsync(veterinerMusaitligi);
            if (ModelState.IsValid)
            {
                _context.Add(veterinerMusaitligi);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerMusaitligi.VeterinerId);
            return View(veterinerMusaitligi);
        }

        // GET: VeterinerMusaitlikleri/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veterinerMusaitligi = await _context.VeterinerMusaitlikleri.FindAsync(id);
            if (veterinerMusaitligi == null)
            {
                return NotFound();
            }
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerMusaitligi.VeterinerId);
            return View(veterinerMusaitligi);
        }

        // POST: VeterinerMusaitlikleri/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitligi veterinerMusaitligi)
        {
            if (id != veterinerMusaitligi.Id)
            {
                return NotFound();
            }
           await MusaitligiKontrolEtAsync(veterinerMusaitligi, id);
            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(veterinerMusaitligi);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!VeterinerMusaitligiExists(veterinerMusaitligi.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["VeterinerId"] = new SelectList(_context.Veterinerler, "Id", "AdSoyad", veterinerMusaitligi.VeterinerId);
            return View(veterinerMusaitligi);
        }

        // GET: VeterinerMusaitlikleri/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var veterinerMusaitligi = await _context.VeterinerMusaitlikleri
                .Include(v => v.Veteriner)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (veterinerMusaitligi == null)
            {
                return NotFound();
            }

            return View(veterinerMusaitligi);
        }

        // POST: VeterinerMusaitlikleri/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var veterinerMusaitligi = await _context.VeterinerMusaitlikleri.FindAsync(id);
            if (veterinerMusaitligi != null)
            {
                _context.VeterinerMusaitlikleri.Remove(veterinerMusaitligi);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        private async Task MusaitligiKontrolEtAsync(
    VeterinerMusaitligi musaitlik, int? duzenlenenId = null)
{
    if (!ModelState.IsValid)
        return;

    var klinik = await _context.KlinikCalismaSaatleri
        .SingleOrDefaultAsync(k => k.Gun == musaitlik.Gun);

    if (klinik == null)
    {
        ModelState.AddModelError("", "Klinik seçilen gün kapalıdır.");
        return;
    }

    if (musaitlik.BaslangicSaati < klinik.AcilisSaati ||
        musaitlik.BitisSaati > klinik.KapanisSaati)
    {
        ModelState.AddModelError("", "Müsaitlik aralığı klinik çalışma saatleri içinde olmalıdır.");
        return;
    }

    var ayniGundekiKayitlar = _context.VeterinerMusaitlikleri
        .Where(k => k.VeterinerId == musaitlik.VeterinerId &&
                    k.Gun == musaitlik.Gun);

    if (duzenlenenId.HasValue)
        ayniGundekiKayitlar = ayniGundekiKayitlar.Where(k => k.Id != duzenlenenId.Value);

    bool cakismaVar = await ayniGundekiKayitlar.AnyAsync(k =>
        k.BaslangicSaati < musaitlik.BitisSaati &&
        k.BitisSaati > musaitlik.BaslangicSaati);

    if (cakismaVar)
        ModelState.AddModelError("", "Bu hekimin seçilen gün ve saatte başka bir müsaitlik kaydı var.");
}

        private bool VeterinerMusaitligiExists(int id)
        {
            return _context.VeterinerMusaitlikleri.Any(e => e.Id == id);
        }
    }
}
