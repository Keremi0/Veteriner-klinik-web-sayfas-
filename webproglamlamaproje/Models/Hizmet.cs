using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;


namespace webproglamlamaproje.Models
{
    public class Hizmet
    {
        [Key]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Hizmet Adı")]
        public string HizmetAdi { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [Range(1, 480)]
        [Display(Name = "Hizmet Süresi (Dakika)")]
        public int SureDakika { get; set; }

        [Range(typeof(decimal), "0", "1000000")]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Hizmet Ücreti")]
        public decimal Ucret { get; set; }

        public bool AktifMi { get; set; } = true;

        // Foreign Key
        public int KlinikId { get; set; }

        // Navigation Property
        [ValidateNever]
        public Klinik Klinik { get; set; } = null!;
    }
}
