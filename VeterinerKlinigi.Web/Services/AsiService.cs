using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Dtos;

namespace VeterinerKlinigi.Web.Services;

public class AsiService
{
    private readonly ApplicationDbContext _context;

    public AsiService(ApplicationDbContext context)
    {
        _context = context;
    }

    // Yalnızca giriş yapan üyeye ait aşı kayıtlarını getirir.
    public async Task<List<AsiTakvimiDto>> AsiTakvimiGetirAsync(
        string sahipId,
        string hayvanAdi)
    {
        if (string.IsNullOrWhiteSpace(sahipId) ||
            string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return new List<AsiTakvimiDto>();
        }

        hayvanAdi = hayvanAdi.Trim();

        return await _context.AsiKayitlari
            .AsNoTracking()
            .Where(a =>
                a.EvcilHayvan != null &&
                a.EvcilHayvan.SahipId == sahipId &&
                a.EvcilHayvan.Ad == hayvanAdi)
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => new AsiTakvimiDto
            {
                EvcilHayvanId = a.EvcilHayvanId,
                HayvanAdi = a.EvcilHayvan!.Ad,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi
            })
            .ToListAsync();
    }
}
