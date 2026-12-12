using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil hayvan")]
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Veteriner hekim")]
    [Range(1, int.MaxValue, ErrorMessage = "Veteriner hekim seçiniz.")]
    public int VeterinerId { get; set; }

    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Hizmet")]
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    public int HizmetId { get; set; }

    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Randevu tarihi ve saati")]
    public DateTime BaslangicZamani { get; set; }

    [Display(Name = "Bitiş zamanı")]
    public DateTime BitisZamani { get; set; }

    [Display(Name = "Süre (dakika)")]
    [Range(1, int.MaxValue)]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal Ucret { get; set; }

    [Display(Name = "Randevu durumu")]
    public RandevuDurumu Durum { get; set; }
        = RandevuDurumu.Bekliyor;

    [Display(Name = "Muayene notu")]
    [StringLength(2000)]
    public string? MuayeneNotu { get; set; }
}