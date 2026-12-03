using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class KlinikCalismaSaati : IValidatableObject
    {
        [Key]
        public int CalismaSaatiId { get; set; }

        [Display(Name = "Gün")]
        [EnumDataType(typeof(DayOfWeek))]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Açılış Saati")]
        public TimeOnly AcilisSaati { get; set; }

        [Display(Name = "Kapanış Saati")]
        public TimeOnly KapanisSaati { get; set; }

        [Display(Name = "Kapalı mı?")]
        public bool KapaliMi { get; set; }

        // Foreign Key
        public int KlinikId { get; set; }

        // Navigation Property
        [ValidateNever]
        public Klinik Klinik { get; set; } = null!;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (!KapaliMi && KapanisSaati <= AcilisSaati)
            {
                yield return new ValidationResult(
                    "Kapanış saati açılış saatinden sonra olmalıdır.",
                    new[] { nameof(KapanisSaati) });
            }
        }
    }
}
