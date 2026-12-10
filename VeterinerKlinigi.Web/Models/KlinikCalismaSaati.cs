using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Web.Models;

[Index(nameof(Gun), IsUnique = true)]
public class KlinikCalismaSaati : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Bir gün seçiniz.")]
    [EnumDataType(typeof(DayOfWeek))]
    public DayOfWeek? Gun { get; set; }

    [Display(Name = "Açılış saati")]
    [Required(ErrorMessage = "Açılış saatini giriniz.")]
    [DataType(DataType.Time)]
    public TimeOnly? AcilisSaati { get; set; }

    [Display(Name = "Kapanış saati")]
    [Required(ErrorMessage = "Kapanış saatini giriniz.")]
    [DataType(DataType.Time)]
    public TimeOnly? KapanisSaati { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AcilisSaati.HasValue && KapanisSaati.HasValue &&
            KapanisSaati.Value <= AcilisSaati.Value)
        {
            yield return new ValidationResult(
                "Kapanış saati açılış saatinden sonra olmalıdır.",
                new[] { nameof(KapanisSaati) });
        }
    }
}