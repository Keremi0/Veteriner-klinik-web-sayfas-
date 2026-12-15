
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class AsiKaydi : IValidatableObject
    {
        [Key]
        public int AsiKaydiId { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uygulama tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Uygulama Tarihi")]
        public DateOnly UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Aşı Tarihi")]
        public DateOnly? SonrakiAsiTarihi { get; set; }

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime KayitTarihi { get; set; }
            = DateTime.UtcNow;

        // Evcil hayvan ilişkisi
        public int EvcilHayvanId { get; set; }

        [ValidateNever]
        public EvcilHayvan EvcilHayvan { get; set; }
            = null!;

        // Veteriner ilişkisi
        public int VeterinerId { get; set; }

        [ValidateNever]
        public Veteriner Veteriner { get; set; }
            = null!;

        // Bu aşı kaydının tamamladığı önceki aşı planı
        public int? OncekiAsiKaydiId { get; set; }

        [ValidateNever]
        public AsiKaydi? OncekiAsiKaydi { get; set; }

        // Bu kayıtta planlanan dozu tamamlayan aşı kaydı
        [ValidateNever]
        public AsiKaydi? SonrakiDozKaydi { get; set; }

        // Aşının uygulandığı randevu
        public int? RandevuId { get; set; }

        [ValidateNever]
        public Randevu? Randevu { get; set; }

        // Özel veri doğrulama kuralları
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            var bugun =
                DateOnly.FromDateTime(DateTime.Today);

            if (UygulamaTarihi == DateOnly.MinValue)
            {
                yield return new ValidationResult(
                    "Uygulama tarihi zorunludur.",
                    new[] { nameof(UygulamaTarihi) });
            }

            if (UygulamaTarihi > bugun)
            {
                yield return new ValidationResult(
                    "Uygulama tarihi ileri bir tarih olamaz.",
                    new[] { nameof(UygulamaTarihi) });
            }

            if (SonrakiAsiTarihi.HasValue &&
                SonrakiAsiTarihi.Value <= UygulamaTarihi)
            {
                yield return new ValidationResult(
                    "Sonraki aşı tarihi uygulama tarihinden " +
                    "sonra olmalıdır.",
                    new[] { nameof(SonrakiAsiTarihi) });
            }
        }
    }
}
