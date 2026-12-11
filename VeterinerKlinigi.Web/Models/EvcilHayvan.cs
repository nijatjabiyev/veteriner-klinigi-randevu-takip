using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Web.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Display(Name = "Hayvanın adı")]
    [Required(ErrorMessage = "Hayvanın adını giriniz.")]
    [StringLength(100)]
    public string Ad { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "Hayvanın türünü giriniz.")]
    [StringLength(100)]
    public string Tur { get; set; } = string.Empty;

    [Display(Name = "Irk")]
    [Required(ErrorMessage = "Hayvanın ırkını giriniz.")]
    [StringLength(100)]
    public string Irk { get; set; } = string.Empty;

    [Display(Name = "Doğum tarihi")]
    [Required(ErrorMessage = "Doğum tarihini giriniz.")]
    [DataType(DataType.Date)]
    public DateOnly? DogumTarihi { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "Hayvanın kilosunu giriniz.")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335",
        MinimumIsExclusive = true, ErrorMessage = "Kilo sıfırdan büyük olmalıdır.")]
    public decimal? Kilo { get; set; }

    public string SahipId { get; set; } = string.Empty;
    public IdentityUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
}