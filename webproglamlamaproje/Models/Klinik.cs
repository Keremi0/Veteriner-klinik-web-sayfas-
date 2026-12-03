using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.Models
{
    public class Klinik
    {
        [Key]
        public int KlinikId { get; set; }

        [Required(ErrorMessage = "Klinik adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Klinik Adı")]
        public string KlinikAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres zorunludur.")]
        [StringLength(300)]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon zorunludur.")]
        [Phone]
        [StringLength(20)]
        public string Telefon { get; set; } = string.Empty;

        [EmailAddress]
        [StringLength(100)]
        public string? Email { get; set; }

        public bool AktifMi { get; set; } = true;

        // Navigation Properties
        public ICollection<Hizmet> Hizmetler { get; set; }
            = new List<Hizmet>();

        public ICollection<KlinikCalismaSaati> CalismaSaatleri { get; set; }
            = new List<KlinikCalismaSaati>();
    
    }
}
