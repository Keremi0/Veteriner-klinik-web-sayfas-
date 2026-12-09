
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class HayvanSahibi
    {
        [Key]
        public int HayvanSahibiId { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string Soyad { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Adres { get; set; }

        [Display(Name = "Kayıt Tarihi")]
        public DateTime KayitTarihi { get; set; }
            = DateTime.UtcNow;

        // Identity kullanıcı ilişkisi
        [Required]
        public string UserId { get; set; } = string.Empty;

        [ValidateNever]
        public IdentityUser User { get; set; } = null!;

        public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; }= new List<EvcilHayvan>();
    }
}

