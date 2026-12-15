using VeterinerKlinigi.Web.Dtos;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class RandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<string?> UygunlukKontrolAsync(
        int veterinerId,
        int hizmetId,
        DateTime baslangicZamani,
        int? mevcutRandevuId = null)
    {
        // Geçmiş tarih kontrolü
        if (baslangicZamani <= DateTime.Now)
        {
            return "Geçmiş bir tarihe randevu alınamaz.";
        }

        // Hizmet kontrolü
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
        {
            return "Seçilen hizmet bulunamadı.";
        }

        // Veterinerin seçilen hizmeti verebilme kontrolü
        var hizmetVerebilir = await _context.Veterinerler
            .AnyAsync(v => v.Id == veterinerId &&
                v.Hizmetler.Any(h => h.Id == hizmetId));

        if (!hizmetVerebilir)
        {
            return "Seçilen veteriner bu hizmeti vermiyor.";
        }

        // Randevunun bitiş zamanını hesapla
        if (hizmet.SureDakika <= 0 ||
            hizmet.SureDakika >= 1440 ||
            baslangicZamani.TimeOfDay.TotalMinutes +
                hizmet.SureDakika >= 1440)
        {
            return "Hizmet süresi aynı gün içinde tamamlanmalıdır.";
        }

        var bitisZamani =
            baslangicZamani.AddMinutes(hizmet.SureDakika);

        var gun = baslangicZamani.DayOfWeek;

        var baslangicSaati =
            TimeOnly.FromDateTime(baslangicZamani);

        var bitisSaati =
            TimeOnly.FromDateTime(bitisZamani);

        // Klinik çalışma saatlerini kontrol et
        var klinikSaati = await _context.KlinikCalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Gun == gun);

        if (klinikSaati == null ||
            !klinikSaati.AcilisSaati.HasValue ||
            !klinikSaati.KapanisSaati.HasValue)
        {
            return "Klinik seçilen gün kapalıdır.";
        }

        if (baslangicSaati < klinikSaati.AcilisSaati.Value ||
            bitisSaati > klinikSaati.KapanisSaati.Value)
        {
            return "Randevu klinik çalışma saatleri dışındadır.";
        }

        // Veterinerin müsaitliğini kontrol et
        var veterinerMusait = await _context.VeterinerMusaitlikleri
            .AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == gun &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);

        if (!veterinerMusait)
        {
            return "Veteriner seçilen saat aralığında müsait değildir.";
        }

        // Mevcut randevularla çakışma kontrolü
        var cakismaVar = await _context.Randevular
            .AnyAsync(r =>
                r.VeterinerId == veterinerId &&
                (!mevcutRandevuId.HasValue ||
                    r.Id != mevcutRandevuId.Value) &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi &&
                r.BaslangicZamani < bitisZamani &&
                r.BitisZamani > baslangicZamani);

        if (cakismaVar)
        {
            return "Seçilen saat aralığında başka bir randevu bulunmaktadır.";
        }

        return null;
    }
    public async Task<List<TimeOnly>> UygunSaatleriGetirAsync(
    int veterinerId,
    int hizmetId,
    DateOnly tarih,
    int? mevcutRandevuId = null)
    {
        var uygunSaatler = new List<TimeOnly>();

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
        {
            return uygunSaatler;
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null || hizmet.SureDakika <= 0 ||
            hizmet.SureDakika >= 1440)
        {
            return uygunSaatler;
        }

        var hizmetVerebilir = await _context.Veterinerler
            .AnyAsync(v => v.Id == veterinerId &&
                v.Hizmetler.Any(h => h.Id == hizmetId));

        if (!hizmetVerebilir)
        {
            return uygunSaatler;
        }

        var gun = tarih.DayOfWeek;

        var klinik = await _context.KlinikCalismaSaatleri
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Gun == gun);

        if (klinik == null ||
            !klinik.AcilisSaati.HasValue ||
            !klinik.KapanisSaati.HasValue)
        {
            return uygunSaatler;
        }

        var musaitlikler = await _context.VeterinerMusaitlikleri
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId &&
                        m.Gun == gun &&
                        m.BaslangicSaati.HasValue &&
                        m.BitisSaati.HasValue)
            .ToListAsync();

        if (musaitlikler.Count == 0)
        {
            return uygunSaatler;
        }

        var gunBaslangici = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = tarih.ToDateTime(TimeOnly.MaxValue);

        var randevular = await _context.Randevular
            .AsNoTracking()
            .Where(r =>
                r.VeterinerId == veterinerId &&
                (!mevcutRandevuId.HasValue ||
                    r.Id != mevcutRandevuId.Value) &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi &&
                r.BaslangicZamani <= gunSonu &&
                r.BitisZamani > gunBaslangici)
            .Select(r => new
            {
                r.BaslangicZamani,
                r.BitisZamani
            })
            .ToListAsync();

        var simdi = DateTime.Now;

        foreach (var musaitlik in musaitlikler)
        {
            var baslangic = musaitlik.BaslangicSaati!.Value;
            var bitis = musaitlik.BitisSaati!.Value;

            if (baslangic < klinik.AcilisSaati.Value)
            {
                baslangic = klinik.AcilisSaati.Value;
            }

            if (bitis > klinik.KapanisSaati.Value)
            {
                bitis = klinik.KapanisSaati.Value;
            }

            var saat = tarih.ToDateTime(baslangic);
            var mesaiBitisi = tarih.ToDateTime(bitis);

            while ((mesaiBitisi - saat).TotalMinutes >= hizmet.SureDakika)
            {
                var randevuBitisi = saat.AddMinutes(hizmet.SureDakika);

                var cakismaVar = randevular.Any(r =>
                    r.BaslangicZamani < randevuBitisi &&
                    r.BitisZamani > saat);

                if (!cakismaVar && saat > simdi)
                {
                    uygunSaatler.Add(TimeOnly.FromDateTime(saat));
                }

                saat = saat.AddMinutes(15);
            }
        }

        return uygunSaatler
            .Distinct()
            .OrderBy(s => s)
            .ToList();
    }
    public async Task<string?> RandevuOlusturAsync(
        string sahipId,
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateOnly tarih,
        TimeOnly saat)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Hayvanın giriş yapan üyeye ait olduğunu kontrol et
        var hayvanVar = await _context.EvcilHayvanlar
            .AnyAsync(h =>
                h.Id == evcilHayvanId &&
                h.SahipId == sahipId);

        if (!hayvanVar)
        {
            return "Seçilen evcil hayvan bulunamadı.";
        }

        // Hizmet bilgilerini veritabanından al
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
        {
            return "Seçilen hizmet bulunamadı.";
        }

        var baslangicZamani = tarih.ToDateTime(saat);

        // Randevunun uygunluğunu tekrar kontrol et
        var hata = await UygunlukKontrolAsync(
            veterinerId,
            hizmetId,
            baslangicZamani);

        if (hata != null)
        {
            return hata;
        }

        // Gönderilen saat gerçekten seçenekler arasında mı?
        var uygunSaatler = await UygunSaatleriGetirAsync(
            veterinerId,
            hizmetId,
            tarih);

        if (!uygunSaatler.Contains(saat))
        {
            return "Seçilen saat artık uygun değildir.";
        }

        var bitisZamani =
            baslangicZamani.AddMinutes(hizmet.SureDakika);

        // Aynı hayvanın başka bir randevusu var mı?
        var hayvanCakismasi = await _context.Randevular
            .AnyAsync(r =>
                r.EvcilHayvanId == evcilHayvanId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi &&
                r.BaslangicZamani < bitisZamani &&
                r.BitisZamani > baslangicZamani);

        if (hayvanCakismasi)
        {
            return "Evcil hayvanınızın bu saatlerde başka bir randevusu bulunmaktadır.";
        }

        // Yeni randevuyu oluştur
        var randevu = new Randevu
        {
            EvcilHayvanId = evcilHayvanId,
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            BaslangicZamani = baslangicZamani,
            BitisZamani = bitisZamani,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return null;
    }
    public async Task<string?> RandevuDuzenleAsync(
        int id,
        string sahipId,
        int evcilHayvanId,
        int veterinerId,
        int hizmetId,
        DateOnly tarih,
        TimeOnly saat)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        // Randevunun üyeye ait olduğunu kontrol et
        var randevu = await _context.Randevular
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.EvcilHayvan != null &&
                r.EvcilHayvan.SahipId == sahipId);

        if (randevu == null)
        {
            return "Randevu bulunamadı.";
        }

        if (randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return "Yalnızca bekleyen randevular düzenlenebilir.";
        }

        if (randevu.BaslangicZamani <= DateTime.Now)
        {
            return "Geçmiş randevular düzenlenemez.";
        }

        // Yeni seçilen hayvanın sahipliğini kontrol et
        var hayvanVar = await _context.EvcilHayvanlar
            .AnyAsync(h =>
                h.Id == evcilHayvanId &&
                h.SahipId == sahipId);

        if (!hayvanVar)
        {
            return "Seçilen evcil hayvan bulunamadı.";
        }

        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId);

        if (hizmet == null)
        {
            return "Seçilen hizmet bulunamadı.";
        }

        var baslangicZamani = tarih.ToDateTime(saat);

        // Mevcut randevuyu çakışma hesabından çıkar
        var hata = await UygunlukKontrolAsync(
            veterinerId,
            hizmetId,
            baslangicZamani,
            id);

        if (hata != null)
        {
            return hata;
        }

        var uygunSaatler = await UygunSaatleriGetirAsync(
            veterinerId,
            hizmetId,
            tarih,
            id);

        if (!uygunSaatler.Contains(saat))
        {
            return "Seçilen saat uygun değildir.";
        }

        var bitisZamani =
            baslangicZamani.AddMinutes(hizmet.SureDakika);

        // Aynı hayvanın diğer randevularını kontrol et
        var hayvanCakismasi = await _context.Randevular
            .AnyAsync(r =>
                r.Id != id &&
                r.EvcilHayvanId == evcilHayvanId &&
                r.Durum != RandevuDurumu.Reddedildi &&
                r.Durum != RandevuDurumu.IptalEdildi &&
                r.BaslangicZamani < bitisZamani &&
                r.BitisZamani > baslangicZamani);

        if (hayvanCakismasi)
        {
            return "Evcil hayvanınızın bu saatlerde başka bir randevusu bulunmaktadır.";
        }

        // Randevu bilgilerini güncelle
        randevu.EvcilHayvanId = evcilHayvanId;
        randevu.VeterinerId = veterinerId;
        randevu.HizmetId = hizmetId;
        randevu.BaslangicZamani = baslangicZamani;
        randevu.BitisZamani = bitisZamani;
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();

        return null;
    }
    public async Task<bool> RandevuIptalAsync(
        int id, string sahipId)
    {
        var simdi = DateTime.Now;

        var etkilenen = await _context.Randevular
            .Where(r =>
                r.Id == id &&
                r.EvcilHayvan != null &&
                r.EvcilHayvan.SahipId == sahipId &&
                r.BaslangicZamani > simdi &&
                (r.Durum == RandevuDurumu.Bekliyor ||
                 r.Durum == RandevuDurumu.Onaylandi))
            .ExecuteUpdateAsync(ayarlar => ayarlar
                .SetProperty(
                    r => r.Durum,
                    RandevuDurumu.IptalEdildi));

        return etkilenen == 1;
    }

    public async Task<bool> RandevuSilAsync(
        int id, string sahipId)
    {
        var etkilenen = await _context.Randevular
            .Where(r =>
                r.Id == id &&
                r.EvcilHayvan != null &&
                r.EvcilHayvan.SahipId == sahipId &&
                (r.Durum == RandevuDurumu.IptalEdildi ||
                 r.Durum == RandevuDurumu.Reddedildi))
            .ExecuteDeleteAsync();

        return etkilenen == 1;
    }
    // Randevu onaylama ve reddetme işlemleri
    public async Task<bool> RandevuKararAsync(
        int id,
        string kullaniciId,
        bool adminMi,
        RandevuDurumu yeniDurum)
    {
        // Yalnızca onaylama ve reddetme işlemlerine izin ver
        if (yeniDurum != RandevuDurumu.Onaylandi &&
            yeniDurum != RandevuDurumu.Reddedildi)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(kullaniciId))
            return false;

        var simdi = DateTime.Now;

        var sorgu = _context.Randevular
            .Where(r =>
                r.Id == id &&
                r.Durum == RandevuDurumu.Bekliyor &&
                r.BaslangicZamani > simdi);

        // Veteriner yalnızca kendi randevularında işlem yapabilir
        if (!adminMi)
        {
            sorgu = sorgu.Where(r =>
                r.Veteriner != null &&
                r.Veteriner.KullaniciId == kullaniciId);
        }

        var etkilenen = await sorgu
            .ExecuteUpdateAsync(ayarlar => ayarlar
                .SetProperty(r => r.Durum, yeniDurum));

        return etkilenen == 1;
    }
    // Veterinerin muayeneyi tamamlaması
    public async Task<bool> MuayeneTamamlaAsync(
        int randevuId,
        string kullaniciId,
        string? muayeneNotu)
    {
        if (string.IsNullOrWhiteSpace(kullaniciId))
            return false;

        if (randevuId <= 0)
            return false;

        if (muayeneNotu != null && muayeneNotu.Length > 2000)
            return false;

        muayeneNotu = string.IsNullOrWhiteSpace(muayeneNotu)
            ? null
            : muayeneNotu.Trim();

        var simdi = DateTime.Now;

        var etkilenen = await _context.Randevular
            .Where(r =>
                r.Id == randevuId &&
                r.Veteriner != null &&
                r.Veteriner.KullaniciId == kullaniciId &&
                r.Durum == RandevuDurumu.Onaylandi &&
                r.BaslangicZamani <= simdi)
            .ExecuteUpdateAsync(ayarlar => ayarlar
                .SetProperty(
                    r => r.MuayeneNotu,
                    muayeneNotu)
                .SetProperty(
                    r => r.Durum,
                    RandevuDurumu.Tamamlandi));

        return etkilenen == 1;
    }

    // Seçilen hizmeti veren veterinerleri listeler.
    public async Task<List<VeterinerDto>> VeterinerleriGetirAsync(
        int hizmetId)
    {
        return await _context.Veterinerler
            .AsNoTracking()
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto
            {
                Id = v.Id,
                AdSoyad = v.AdSoyad,
                UzmanlikAlanlari = v.UzmanlikAlanlari
            })
            .ToListAsync();
    }

}