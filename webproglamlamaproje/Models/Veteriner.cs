
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class Veteriner
    {
        [Key]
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

        [Display(Name = "Aktif mi?")]
        public bool AktifMi { get; set; } = true;

        // Identity kullanıcı ilişkisi
        [Required]
        public string UserId { get; set; } = string.Empty;

        [ValidateNever]
        public IdentityUser User { get; set; } = null!;

        // Klinik ilişkisi
        public int KlinikId { get; set; }

        [ValidateNever]
        public Klinik Klinik { get; set; } = null!;

        // Hizmet ilişkileri
        public ICollection<VeterinerHizmet> VeterinerHizmetleri
        { get; set; } = new List<VeterinerHizmet>();

        // Müsaitlik ilişkileri
        public ICollection<VeterinerMusaitlik> Musaitlikler
        { get; set; } = new List<VeterinerMusaitlik>();

        // Veteriner tarafından oluşturulan aşı kayıtları
        public ICollection<AsiKaydi> AsiKayitlari { get; set; }
            = new List<AsiKaydi>();
    }
}
