using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class AsiService
{
    private readonly ApplicationDbContext _context;

    public AsiService(ApplicationDbContext context)
    {
        _context = context;
    }

    private IQueryable<AsiKaydi> UyeninAsilari(string sahipId)
    {
        return _context.AsiKayitlari.AsNoTracking()
            .Where(a => a.EvcilHayvan != null && a.EvcilHayvan.SahipId == sahipId)
            .OrderByDescending(a => a.YapildigiTarih);
    }

    public async Task<List<AsiKaydi>> HayvanAsilariniGetirAsync(string sahipId, int hayvanId)
    {
        if (string.IsNullOrWhiteSpace(sahipId))
            return new List<AsiKaydi>();

        return await UyeninAsilari(sahipId)
            .Where(a => a.EvcilHayvanId == hayvanId)
            .ToListAsync();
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

        return await UyeninAsilari(sahipId)
            .Where(a => a.EvcilHayvan!.Ad == hayvanAdi)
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
