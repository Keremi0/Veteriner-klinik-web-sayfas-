
using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class HayvanSahibiProfilViewModel
    {
        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Ad")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Soyad")]
        public string Soyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
        [StringLength(20)]
        [Display(Name = "Telefon Numarası")]
        public string? Telefon { get; set; }

        [StringLength(300)]
        [Display(Name = "Adres")]
        public string? Adres { get; set; }
    }
}

