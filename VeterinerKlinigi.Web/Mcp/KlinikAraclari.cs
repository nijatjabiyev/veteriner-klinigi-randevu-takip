using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Mcp;

[McpServerToolType]
public class KlinikAraclari
{
    // Hizmete göre veterinerleri listeler.
    [McpServerTool(Name = "veterinerleri_listele")]
    [Description("Seçilen hizmeti veren veteriner hekimleri listeler.")]
    public static async Task<string> VeterinerleriListele(
        RandevuService randevuService,
        [Description("Hizmet numarası")] int hizmetId)
    {
        if (hizmetId <= 0)
            return "Geçerli bir hizmet numarası giriniz.";

        var veterinerler = await randevuService
            .VeterinerleriGetirAsync(hizmetId);

        if (veterinerler.Count == 0)
            return "Bu hizmeti veren veteriner bulunamadı.";

        return JsonSerializer.Serialize(veterinerler);
    }

    // Veterinerin uygun randevu saatlerini getirir.
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Veterinerin seçilen hizmet ve tarih için uygun randevu saatlerini getirir.")]
    public static async Task<string> UygunSaatler(
        RandevuService randevuService,
        [Description("Veteriner numarası")] int veterinerId,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Randevu tarihi, YYYY-MM-DD biçiminde")] DateOnly tarih)
    {
        if (veterinerId <= 0 || hizmetId <= 0)
            return "Geçerli veteriner ve hizmet seçiniz.";

        if (tarih < DateOnly.FromDateTime(DateTime.Today))
            return "Geçmiş bir tarih seçilemez.";

        var saatler = await randevuService
            .UygunSaatleriGetirAsync(
                veterinerId,
                hizmetId,
                tarih);

        if (saatler.Count == 0)
            return "Seçilen tarih için uygun saat bulunamadı.";

        return JsonSerializer.Serialize(new
        {
            VeterinerId = veterinerId,
            HizmetId = hizmetId,
            Tarih = tarih,
            Saatler = saatler.Select(s => s.ToString("HH:mm"))
        });
    }

    // Üyenin kendi hayvanının aşı kayıtlarını getirir.
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Üyenin evcil hayvanının aşı geçmişini ve sonraki doz tarihlerini getirir.")]
    public static async Task<string> AsiTakvimi(
        AsiService asiService,
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvanın adı")] string hayvanAdi)
    {
        var sahipId = kullanici.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(sahipId))
            return "Kullanıcı bilgisi alınamadı.";

        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return "Hayvan adını giriniz.";

        var kayitlar = await asiService
            .AsiTakvimiGetirAsync(sahipId, hayvanAdi);

        if (kayitlar.Count == 0)
            return "Bu hayvan için aşı kaydı bulunamadı.";

        return JsonSerializer.Serialize(kayitlar);
    }

    // Üyenin kendi hayvanı için randevu oluşturur.
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Üyenin kendi hayvanı için Bekliyor durumunda randevu oluşturur. Kullanıcının onayından sonra çağrılmalıdır.")]
    public static async Task<string> RandevuOlustur(
        RandevuService randevuService,
        ClaimsPrincipal kullanici,
        [Description("Evcil hayvan numarası")] int evcilHayvanId,
        [Description("Veteriner numarası")] int veterinerId,
        [Description("Hizmet numarası")] int hizmetId,
        [Description("Randevu tarihi, YYYY-MM-DD biçiminde")] DateOnly tarih,
        [Description("Randevu saati, HH:mm:ss biçiminde")] TimeOnly saat)
    {
        var sahipId = kullanici.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(sahipId))
            return "Kullanıcı bilgisi alınamadı.";

        if (evcilHayvanId <= 0 || veterinerId <= 0 || hizmetId <= 0)
            return "Geçersiz randevu bilgileri.";

        var hata = await randevuService.RandevuOlusturAsync(
            sahipId,
            evcilHayvanId,
            veterinerId,
            hizmetId,
            tarih,
            saat);

        if (hata != null)
            return hata;

        return "Randevunuz oluşturuldu. Durum: Bekliyor.";
    }
}
