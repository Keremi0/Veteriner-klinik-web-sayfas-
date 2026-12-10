
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public enum HayvanCinsiyet
    {
        [Display(Name = "Bilinmiyor")]
        Bilinmiyor = 0,

        [Display(Name = "Erkek")]
        Erkek = 1,

        [Display(Name = "Dişi")]
        Disi = 2
    }

    public class EvcilHayvan : IValidatableObject
    {
        [Key]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Hayvan Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hayvan türü zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Irk")]
        public string Irk { get; set; } = string.Empty;

        [EnumDataType(typeof(HayvanCinsiyet))]
        [Display(Name = "Cinsiyet")]
        public HayvanCinsiyet Cinsiyet { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.001, 10000,
            ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
        [Column(TypeName = "decimal(8,3)")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime KayitTarihi { get; set; }
            = DateTime.UtcNow;

        // Hayvan sahibi ilişkisi
        public int HayvanSahibiId { get; set; }

        [ValidateNever]
        public HayvanSahibi HayvanSahibi { get; set; }
            = null!;

        // Evcil hayvanın aşı geçmişi
        public ICollection<AsiKaydi> AsiKayitlari { get; set; }
            = new List<AsiKaydi>();

        // Özel veri doğrulaması
        public IEnumerable<ValidationResult> Validate(
            ValidationContext validationContext)
        {
            if (DogumTarihi == DateOnly.MinValue)
            {
                yield return new ValidationResult(
                    "Doğum tarihi zorunludur.",
                    new[] { nameof(DogumTarihi) });
            }

            if (DogumTarihi >
                DateOnly.FromDateTime(DateTime.Today))
            {
                yield return new ValidationResult(
                    "Doğum tarihi ileri bir tarih olamaz.",
                    new[] { nameof(DogumTarihi) });
            }
        }
    }
}
