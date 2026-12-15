using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

[ApiController]
[Route("api/veterinerler")]
[Authorize(Roles = "Üye")]
public class VeterinerApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly RandevuService _randevuService;
    private readonly UserManager<IdentityUser> _kullaniciYoneticisi;

    public VeterinerApiController(
        ApplicationDbContext context,
        RandevuService randevuService,
        UserManager<IdentityUser> kullaniciYoneticisi)
    {
        _context = context;
        _randevuService = randevuService;
        _kullaniciYoneticisi = kullaniciYoneticisi;
    }

    // Seçilen hizmeti veren veterinerleri getirir.
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(
        [FromQuery] int hizmetId)
    {
        if (hizmetId <= 0)
            return BadRequest("Geçerli bir hizmet seçiniz.");

        var hizmetVar = await _context.Hizmetler
            .AnyAsync(h => h.Id == hizmetId);

        if (!hizmetVar)
            return NotFound("Hizmet bulunamadı.");

        var veterinerler = await _randevuService
            .VeterinerleriGetirAsync(hizmetId);

        return Ok(veterinerler);
    }

    // Veterinerin seçilen tarihteki uygun saatlerini getirir.
    [HttpGet("uygun-saatler")]
    public async Task<ActionResult<UygunSaatDto>> UygunSaatler(
        [FromQuery] int veterinerId,
        [FromQuery] int hizmetId,
        [FromQuery] DateOnly tarih,
        [FromQuery] int? mevcutRandevuId = null)
    {
        if (veterinerId <= 0 || hizmetId <= 0 ||
            tarih == default || mevcutRandevuId <= 0)
        {
            return BadRequest("Geçersiz randevu bilgileri.");
        }

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return BadRequest("Geçmiş bir tarih seçilemez.");

        var veterinerVar = await _context.Veterinerler
            .AnyAsync(v => v.Id == veterinerId);

        if (!veterinerVar)
            return NotFound("Veteriner bulunamadı.");

        var hizmetVar = await _context.Hizmetler
            .AnyAsync(h => h.Id == hizmetId);

        if (!hizmetVar)
            return NotFound("Hizmet bulunamadı.");

        // Düzenlenen randevu kullanıcıya ait olmalıdır.
        if (mevcutRandevuId.HasValue)
        {
            var sahipId = _kullaniciYoneticisi.GetUserId(User);

            if (sahipId == null)
                return Unauthorized();

            var randevuVar = await _context.Randevular
                .AnyAsync(r =>
                    r.Id == mevcutRandevuId.Value &&
                    r.EvcilHayvan != null &&
                    r.EvcilHayvan.SahipId == sahipId &&
                    r.Durum == RandevuDurumu.Bekliyor &&
                    r.BaslangicZamani > DateTime.Now);

            if (!randevuVar)
                return NotFound("Randevu bulunamadı.");
        }

        var saatler = await _randevuService
            .UygunSaatleriGetirAsync(
                veterinerId,
                hizmetId,
                tarih,
                mevcutRandevuId);

        var sonuc = new UygunSaatDto
        {
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Tarih = tarih,
            Saatler = saatler
                .Select(s => s.ToString("HH:mm"))
                .ToList()
        };

        return Ok(sonuc);
    }
}
