using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class RandevuAsiViewModel : IValidatableObject
    {
        [Display(Name = "Önceki Aşı Planı")]
        public int? OncekiAsiKaydiId { get; set; }

        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string? AsiAdi { get; set; }

        [Required(ErrorMessage =
            "Uygulama tarihi giriniz.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateOnly? UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateOnly? SonrakiAsiTarihi { get; set; }

        [StringLength(500)]
        [Display(Name = "Aşı Açıklaması")]
        public string? Aciklama { get; set; }

        [Required(ErrorMessage =
            "Muayene notu giriniz.")]
        [StringLength(2000)]
        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; }
            = string.Empty;

        [Required]
        public string RowVersion { get; set; }
            = string.Empty;

        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (!OncekiAsiKaydiId.HasValue &&
                string.IsNullOrWhiteSpace(AsiAdi))
            {
                yield return new ValidationResult(
                    "Yeni aşı için aşı adı giriniz.",
                    new[] { nameof(AsiAdi) });
            }

            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            if (UygulamaTarihi.HasValue &&
                (UygulamaTarihi.Value > bugun ||
                 UygulamaTarihi.Value == DateOnly.MinValue))
            {
                yield return new ValidationResult(
                    "Geçerli bir uygulama tarihi giriniz.",
                    new[] { nameof(UygulamaTarihi) });
            }

            if (UygulamaTarihi.HasValue &&
                SonrakiAsiTarihi.HasValue &&
                SonrakiAsiTarihi.Value <=
                UygulamaTarihi.Value)
            {
                yield return new ValidationResult(
                    "Sonraki aşı tarihi uygulama tarihinden sonra olmalıdır.",
                    new[] { nameof(SonrakiAsiTarihi) });
            }
        }
    }
}