using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

public class VeterinerMusaitligi : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Veteriner hekim")]
    [Range(1, int.MaxValue, ErrorMessage = "Bir veteriner hekim seçiniz.")]
    public int VeterinerId { get; set; }

    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Bir gün seçiniz.")]
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek? Gun { get; set; }

    [Display(Name = "Başlangıç saati")]
    [Required(ErrorMessage = "Başlangıç saatini giriniz.")]
    [DataType(DataType.Time)]
    public TimeOnly? BaslangicSaati { get; set; }

    [Display(Name = "Bitiş saati")]
    [Required(ErrorMessage = "Bitiş saatini giriniz.")]
    [DataType(DataType.Time)]
    public TimeOnly? BitisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaslangicSaati.HasValue && BitisSaati.HasValue &&
            BitisSaati.Value <= BaslangicSaati.Value)
        {
            yield return new ValidationResult(
                "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                new[] { nameof(BitisSaati) });
        }
    }
}