
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class VeterinerMusaitlik : IValidatableObject
    {
        [Key]
        public int MusaitlikId { get; set; }

        [Display(Name = "Gün")]
        [EnumDataType(typeof(DayOfWeek))]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç Saati")]
        public TimeOnly BaslangicSaati { get; set; }

        [Display(Name = "Bitiş Saati")]
        public TimeOnly BitisSaati { get; set; }

        [Display(Name = "İzinli mi?")]
        public bool IzinliMi { get; set; }

        // Foreign Key
        public int VeterinerId { get; set; }

        [ValidateNever]
        public Veteriner Veteriner { get; set; } = null!;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (!IzinliMi && BitisSaati <= BaslangicSaati)
            {
                yield return new ValidationResult(
                    "Bitiş saati başlangıç saatinden sonra olmalıdır.",
                    new[] { nameof(BitisSaati) });
            }
        }
    }
}
