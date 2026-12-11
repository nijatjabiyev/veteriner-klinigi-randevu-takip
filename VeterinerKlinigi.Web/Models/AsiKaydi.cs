using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class AsiKaydi
{
    public int Id { get; set; }

    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "Aşının adını giriniz.")]
    [StringLength(100)]
    public string AsiAdi { get; set; } = string.Empty;

    [Display(Name = "Yapıldığı tarih")]
    [Required(ErrorMessage = "Aşının yapıldığı tarihi giriniz.")]
    [DataType(DataType.Date)]
    public DateOnly? YapildigiTarih { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    [DataType(DataType.Date)]
    public DateOnly? SonrakiDozTarihi { get; set; }
}