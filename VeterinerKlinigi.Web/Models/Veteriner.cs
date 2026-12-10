using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Web.Models;

[Index(nameof(KullaniciId), IsUnique = true)]
public class Veteriner
{
    public int Id { get; set; }

    [Display(Name = "Ad soyad")]
    [Required(ErrorMessage = "Veteriner hekimin adını ve soyadını giriniz.")]
    [StringLength(100)]
    public string AdSoyad { get; set; } = string.Empty;

    [Display(Name = "Uzmanlık alanları")]
    [Required(ErrorMessage = "En az bir uzmanlık alanı giriniz.")]
    [StringLength(250)]
    public string UzmanlikAlanlari { get; set; } = string.Empty;

    [Display(Name = "Giriş hesabı")]
    [Required]
    public string KullaniciId { get; set; } = string.Empty;

    public IdentityUser? Kullanici { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
}