using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class AsiTamamlamaViewModel : IValidatableObject
    {
        [Required(ErrorMessage =
            "Uygulama tarihi giriniz.")]

        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateOnly? UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateOnly? SonrakiAsiTarihi { get; set; }

        [StringLength(500, ErrorMessage =
            "Açıklama en fazla 500 karakter olabilir.")]

        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            if (UygulamaTarihi.HasValue)
            {
                if (UygulamaTarihi.Value > bugun ||
                    UygulamaTarihi.Value == DateOnly.MinValue)
                {
                    yield return new ValidationResult(
                        "Geçerli bir uygulama tarihi giriniz.",
                        new[] { nameof(UygulamaTarihi) });
                }
            }

            if (UygulamaTarihi.HasValue &&
                SonrakiAsiTarihi.HasValue &&
                SonrakiAsiTarihi.Value <= UygulamaTarihi.Value)
            {
                yield return new ValidationResult(
                    "Sonraki aşı tarihi uygulama tarihinden sonra olmalıdır.",
                    new[] { nameof(SonrakiAsiTarihi) });
            }
        }
    }
}