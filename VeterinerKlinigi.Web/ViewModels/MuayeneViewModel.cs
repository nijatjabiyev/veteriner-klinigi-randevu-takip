using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.ViewModels;

public class MuayeneViewModel
{
    public int RandevuId { get; set; }

    public string HayvanAdi { get; set; } = string.Empty;

    public string HayvanTuru { get; set; } = string.Empty;

    public string HizmetAdi { get; set; } = string.Empty;

    public DateTime RandevuTarihi { get; set; }

    [Display(Name = "Muayene notu")]
    [StringLength(2000,
        ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    public string? MuayeneNotu { get; set; }
}