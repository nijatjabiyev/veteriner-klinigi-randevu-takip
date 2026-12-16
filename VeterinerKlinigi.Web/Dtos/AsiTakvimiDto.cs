namespace VeterinerKlinigi.Web.Dtos;

public class AsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string AsiAdi { get; set; } = string.Empty;

    public DateOnly? YapildigiTarih { get; set; }

    public DateOnly? SonrakiDozTarihi { get; set; }
}
