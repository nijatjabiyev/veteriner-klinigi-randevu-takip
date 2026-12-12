using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinigi.Web.ViewModels;

public class RandevuFormViewModel
{
    public int Id { get; set; }
    [Display(Name = "Evcil hayvan")]
    [Required(ErrorMessage = "Evcil hayvanınızı seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hayvan seçiniz.")]
    public int? EvcilHayvanId { get; set; }

    [Display(Name = "Hizmet")]
    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int? HizmetId { get; set; }

    [Display(Name = "Veteriner hekim")]
    [Required(ErrorMessage = "Veteriner hekim seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hekim seçiniz.")]
    public int? VeterinerId { get; set; }

    [Display(Name = "Randevu tarihi")]
    [Required(ErrorMessage = "Randevu tarihini seçiniz.")]
    [DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }

    [Display(Name = "Randevu saati")]
    [Required(ErrorMessage = "Uygun bir saat seçiniz.")]
    [DataType(DataType.Time)]
    public TimeOnly? Saat { get; set; }

    public List<SelectListItem> Hayvanlar { get; set; } = new();

    public List<SelectListItem> Hizmetler { get; set; } = new();

    public List<SelectListItem> Veterinerler { get; set; } = new();

    public List<TimeOnly> UygunSaatler { get; set; } = new();
}