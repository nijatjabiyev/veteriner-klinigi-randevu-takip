using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Data;

// Yalnızca yerel sunum için, açıkça istendiğinde yüklenir.
public static class OrnekVeriler
{
    public static async Task YukleAsync(ApplicationDbContext db,
        UserManager<IdentityUser> hesaplar, string? parola)
    {
        using var islem = await db.Database.BeginTransactionAsync();

        // Var olan bir hesabı örnek kullanıcıya dönüştürme.
        var adresler = Enumerable.Range(1, 6).Select(i => $"demo.uye{i}@example.com")
            .Concat(Enumerable.Range(1, 5).Select(i => $"demo.hekim{i}@example.com"))
            .ToArray();
        foreach (var adres in adresler)
        {
            if (await hesaplar.FindByEmailAsync(adres) != null ||
                await hesaplar.FindByNameAsync(adres) != null)
            {
                Console.WriteLine("Örnek hesaplar mevcut veya adres kullanımda. Yeni kayıt eklenmedi.");
                return;
            }
        }

        if (string.IsNullOrWhiteSpace(parola))
            throw new InvalidOperationException("Örnek hesaplar için OrnekParola ayarını girin.");

        var kullanicilar = new List<IdentityUser>();
        foreach (var adres in adresler)
        {
            var hesap = new IdentityUser { UserName = adres, Email = adres, EmailConfirmed = true };
            Kontrol(await hesaplar.CreateAsync(hesap, parola));
            var rol = adres.StartsWith("demo.hekim") ? "Veteriner" : "Üye";
            Kontrol(await hesaplar.AddToRoleAsync(hesap, rol));
            kullanicilar.Add(hesap);
        }

        // Aynı isimdeki hizmetin mevcut fiyatını ve süresini koru.
        var mevcut = await db.Hizmetler.ToListAsync();
        Hizmet HizmetBul(string ad, int dakika, decimal ucret)
        {
            var bulunan = mevcut.FirstOrDefault(h =>
                string.Equals(h.Ad.Trim(), ad, StringComparison.OrdinalIgnoreCase));
            if (bulunan != null) return bulunan;
            var hizmet = new Hizmet { Ad = ad, SureDakika = dakika, Ucret = ucret };
            db.Hizmetler.Add(hizmet);
            return hizmet;
        }

        var muayene = HizmetBul("Muayene", 30, 750);
        var asi = HizmetBul("Aşı", 20, 500);
        var dis = HizmetBul("Diş temizliği", 45, 1400);
        var bakim = HizmetBul("Tıraş ve bakım", 60, 950);
        var cilt = HizmetBul("Dermatoloji muayenesi", 40, 1100);
        var goz = HizmetBul("Göz muayenesi", 30, 850);
        var ultrason = HizmetBul("Ultrason", 30, 1200);
        var cerrahi = HizmetBul("Cerrahi kontrol", 30, 900);
        var kan = HizmetBul("Kan tahlili", 20, 650);
        var beslenme = HizmetBul("Beslenme danışmanlığı", 30, 600);

        var hekimler = new List<Veteriner>();
        void HekimEkle(string ad, string alan, params Hizmet[] hizmetler)
        {
            hekimler.Add(new Veteriner
            {
                AdSoyad = ad, UzmanlikAlanlari = alan,
                KullaniciId = kullanicilar[6 + hekimler.Count].Id,
                Hizmetler = hizmetler.ToList()
            });
        }

        HekimEkle("Elif Demir", "Koruyucu hekimlik", muayene, asi, beslenme);
        HekimEkle("Emre Arslan", "Cerrahi ve ağız sağlığı", muayene, cerrahi, dis);
        HekimEkle("Selin Aksoy", "Dermatoloji ve bakım", muayene, cilt, bakim);
        HekimEkle("Mert Yıldız", "İç hastalıkları ve görüntüleme", muayene, ultrason, kan);
        HekimEkle("Zeynep Aydın", "Göz hastalıkları ve genel sağlık", muayene, goz, asi);
        db.Veterinerler.AddRange(hekimler);

        var takvim = await db.KlinikCalismaSaatleri.ToListAsync();
        foreach (var gun in Enum.GetValues<DayOfWeek>())
        {
            var mesai = takvim.FirstOrDefault(m => m.Gun == gun);
            if (mesai == null)
            {
                bool haftaSonu = gun is DayOfWeek.Saturday or DayOfWeek.Sunday;
                mesai = new KlinikCalismaSaati
                {
                    Gun = gun,
                    AcilisSaati = new TimeOnly(haftaSonu ? 10 : 9, 0),
                    KapanisSaati = new TimeOnly(haftaSonu ? 16 : 18, 0)
                };
                db.KlinikCalismaSaatleri.Add(mesai);
                takvim.Add(mesai);
            }
            foreach (var hekim in hekimler)
            {
                db.VeterinerMusaitlikleri.Add(new VeterinerMusaitligi
                {
                    Veteriner = hekim, Gun = gun,
                    BaslangicSaati = mesai.AcilisSaati, BitisSaati = mesai.KapanisSaati
                });
            }
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var hayvanlar = new List<EvcilHayvan>();
        void HayvanEkle(string ad, string tur, string irk, int yas, decimal kilo)
        {
            int sira = hayvanlar.Count;
            var hayvan = new EvcilHayvan
            {
                Ad = ad, Tur = tur, Irk = irk, Kilo = kilo,
                SahipId = kullanicilar[sira / 2].Id,
                DogumTarihi = bugun.AddYears(-yas).AddDays(-sira * 9)
            };
            hayvanlar.Add(hayvan);
            hayvan.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Karma aşı", YapildigiTarih = bugun.AddDays(-360 + sira * 4),
                SonrakiDozTarihi = bugun.AddDays(5 + sira * 4)
            });
            hayvan.AsiKayitlari.Add(new AsiKaydi
            {
                AsiAdi = "Kuduz aşısı", YapildigiTarih = bugun.AddDays(-250 + sira * 3),
                SonrakiDozTarihi = bugun.AddDays(115 + sira * 3)
            });
        }

        HayvanEkle("Boncuk", "Kedi", "Tekir", 3, 4.2m);
        HayvanEkle("Max", "Köpek", "Golden Retriever", 5, 28m);
        HayvanEkle("Luna", "Kedi", "British Shorthair", 4, 4.8m);
        HayvanEkle("Tarçın", "Köpek", "Poodle", 2, 6.1m);
        HayvanEkle("Zeytin", "Kedi", "Ankara kedisi", 6, 4.5m);
        HayvanEkle("Atlas", "Köpek", "Husky", 4, 24m);
        HayvanEkle("Misket", "Kedi", "Van kedisi", 5, 5.2m);
        HayvanEkle("Fındık", "Köpek", "Beagle", 3, 12m);
        HayvanEkle("Duman", "Kedi", "Russian Blue", 2, 4.3m);
        HayvanEkle("Karamel", "Köpek", "Cocker Spaniel", 7, 13.5m);
        HayvanEkle("Mia", "Kedi", "Siyam", 3, 3.7m);
        HayvanEkle("Poyraz", "Köpek", "Labrador", 6, 31m);
        db.EvcilHayvanlar.AddRange(hayvanlar);

        // Her satır farklı bir günde, yeni bir hayvan ve yeni bir hekim için oluşturulur.
        void RandevuEkle(int hasta, int hekim, Hizmet hizmet, int gunFarki,
            RandevuDurumu durum, string? not = null)
        {
            var tarih = bugun.AddDays(gunFarki);
            var gun = takvim.Single(m => m.Gun == tarih.DayOfWeek);
            var acilis = tarih.ToDateTime(gun.AcilisSaati!.Value);
            var kapanis = tarih.ToDateTime(gun.KapanisSaati!.Value);
            var baslangic = acilis.AddMinutes((hasta % 5) * 30);
            if (baslangic.AddMinutes(hizmet.SureDakika) > kapanis) baslangic = acilis;
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);
            if (hizmet.SureDakika <= 0 || bitis > kapanis ||
                !hekimler[hekim].Hizmetler.Contains(hizmet))
                throw new InvalidOperationException($"Örnek randevu uygun değil: {tarih} / {hizmet.Ad}");

            db.Randevular.Add(new Randevu
            {
                EvcilHayvan = hayvanlar[hasta], Veteriner = hekimler[hekim],
                Hizmet = hizmet, BaslangicZamani = baslangic, BitisZamani = bitis,
                SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret,
                Durum = durum, MuayeneNotu = not
            });
        }

        RandevuEkle(0, 0, muayene, -12, RandevuDurumu.Tamamlandi, "Genel kontrol yapıldı. Aşı takvimi gözden geçirildi.");
        RandevuEkle(1, 1, dis, -11, RandevuDurumu.Tamamlandi, "Diş temizliği tamamlandı. Ağız bakımı anlatıldı.");
        RandevuEkle(2, 2, cilt, -10, RandevuDurumu.Tamamlandi, "Deri ve tüy yapısı incelendi. Kontrol önerildi.");
        RandevuEkle(3, 3, kan, -9, RandevuDurumu.Tamamlandi, "Kan örneği alındı. Sonuçlar hasta sahibiyle paylaşıldı.");
        RandevuEkle(4, 4, goz, -8, RandevuDurumu.Tamamlandi, "Göz muayenesi tamamlandı. Bulgular kaydedildi.");
        RandevuEkle(5, 0, beslenme, -7, RandevuDurumu.Tamamlandi, "Kilo takibi yapıldı. Beslenme planı değerlendirildi.");
        RandevuEkle(6, 1, cerrahi, -6, RandevuDurumu.Tamamlandi, "Operasyon sonrası kontrol yapıldı.");
        RandevuEkle(7, 3, ultrason, -5, RandevuDurumu.Tamamlandi, "Ultrason görüntüleri değerlendirildi.");
        RandevuEkle(8, 2, bakim, -4, RandevuDurumu.IptalEdildi);
        RandevuEkle(9, 4, goz, -3, RandevuDurumu.Reddedildi);
        RandevuEkle(10, 0, asi, -2, RandevuDurumu.IptalEdildi);
        RandevuEkle(11, 3, kan, -1, RandevuDurumu.Reddedildi);

        RandevuEkle(0, 0, asi, 5, RandevuDurumu.Bekliyor);
        RandevuEkle(1, 1, cerrahi, 2, RandevuDurumu.Onaylandi);
        RandevuEkle(2, 2, bakim, 3, RandevuDurumu.Bekliyor);
        RandevuEkle(3, 3, ultrason, 4, RandevuDurumu.Onaylandi);
        RandevuEkle(4, 4, goz, 1, RandevuDurumu.Bekliyor);
        RandevuEkle(5, 0, beslenme, 6, RandevuDurumu.Onaylandi);
        RandevuEkle(6, 1, dis, 7, RandevuDurumu.Bekliyor);
        RandevuEkle(7, 2, cilt, 8, RandevuDurumu.Onaylandi);
        RandevuEkle(8, 3, kan, 9, RandevuDurumu.Bekliyor);
        RandevuEkle(9, 4, muayene, 10, RandevuDurumu.Onaylandi);
        RandevuEkle(10, 0, muayene, 11, RandevuDurumu.Bekliyor);
        RandevuEkle(11, 3, muayene, 12, RandevuDurumu.Onaylandi);

        await db.SaveChangesAsync();
        await islem.CommitAsync();
        Console.WriteLine("Örnek veriler eklendi: 5 hekim, 6 üye, 12 hayvan, 24 aşı kaydı, 24 randevu.");
    }

    private static void Kontrol(IdentityResult sonuc)
    {
        if (!sonuc.Succeeded)
            throw new InvalidOperationException(string.Join(" ", sonuc.Errors.Select(e => e.Description)));
    }
}
