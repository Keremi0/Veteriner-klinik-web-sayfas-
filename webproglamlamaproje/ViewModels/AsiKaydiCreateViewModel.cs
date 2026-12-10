
using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class AsiKaydiCreateViewModel : IValidatableObject
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Bir hasta seçiniz.")]
        [Display(Name = "Hasta")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateOnly? UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateOnly? SonrakiAsiTarihi { get; set; }

        [StringLength(500)]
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

                if (SonrakiAsiTarihi.HasValue &&
                    SonrakiAsiTarihi.Value <= UygulamaTarihi.Value)
                {
                    yield return new ValidationResult(
                        "Sonraki aşı tarihi uygulama tarihinden " +
                        "sonra olmalıdır.",
                        new[] { nameof(SonrakiAsiTarihi) });
                }
            }
        }
    }
}
