using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class VeterinerEditViewModel
    {
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Ad zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Soyad zorunludur.")]
        [StringLength(50)]
        public string Soyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(150)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? Telefon { get; set; }

        [StringLength(1000)]
        [Display(Name = "Özgeçmiş")]
        public string? Ozgecmis { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Bir klinik seçmelisiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Display(Name = "Aktif Hesap")]
        public bool AktifMi { get; set; }
    }
}