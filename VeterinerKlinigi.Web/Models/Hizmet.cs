using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class Hizmet
{
    public int Id { get; set; }

    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "Hizmet adını giriniz.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Süre (dakika)")]
    [Range(1, 1439, ErrorMessage = "Hizmet süresi 1 ile 1439 dakika arasında olmalıdır.")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        ErrorMessage = "Ücret negatif olamaz.")]
    public decimal Ucret { get; set; }
    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
