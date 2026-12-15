using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class Randevu
    {
        [Key]
        public int RandevuId { get; set; }

        // Evcil hayvan ilişkisi
        public int EvcilHayvanId { get; set; }

        [ValidateNever]
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        // Veteriner ilişkisi
        public int VeterinerId { get; set; }

        [ValidateNever]
        public Veteriner Veteriner { get; set; } = null!;

        // Klinik ilişkisi
        public int KlinikId { get; set; }

        [ValidateNever]
        public Klinik Klinik { get; set; } = null!;

        // Hizmet ilişkisi
        public int HizmetId { get; set; }

        [ValidateNever]
        public Hizmet Hizmet { get; set; } = null!;
    

        // Randevu oluşturulduğundaki hizmet adı
        [Required]
        [StringLength(100)]
        [Display(Name = "Hizmet Adı")]
        public string HizmetAdi { get; set; } = string.Empty;

        // Randevu başlangıç zamanı
        [Display(Name = "Başlangıç Tarihi")]
        public DateTime BaslangicTarihi { get; set; }

        // Randevu bitiş zamanı
        [Display(Name = "Bitiş Tarihi")]
        public DateTime BitisTarihi { get; set; }

        // Randevu oluşturulduğundaki hizmet süresi
        [Range(1, 1440)]
        [Display(Name = "Süre (Dakika)")]
        public int SureDakika { get; set; }

        // Randevu oluşturulduğundaki hizmet ücreti
        [Display(Name = "Ücret")]
        public decimal Ucret { get; set; }

        // Randevu durumu
        [Display(Name = "Randevu Durumu")]
        public RandevuDurum Durum { get; set; }
            = RandevuDurum.Bekliyor;

        // Hayvan sahibinin randevu açıklaması
        [StringLength(500)]
        [Display(Name = "Randevu Açıklaması")]
        public string? Aciklama { get; set; }

        // Veterinerin muayene notu
        [StringLength(2000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }

        // Randevu ret veya iptal nedeni
        [StringLength(500)]
        [Display(Name = "İşlem Nedeni")]
        public string? IslemNedeni { get; set; }

        // Randevu kapsamında uygulanan aşı
        [ValidateNever]
        public AsiKaydi? AsiKaydi { get; set; }

        // Randevunun oluşturulma zamanı
        public DateTime KayitTarihi { get; set; }
            = DateTime.UtcNow;

        // Son durum değişikliği
        public DateTime? DurumDegisiklikTarihi { get; set; }

        // Muayenenin tamamlandığı zaman
        public DateTime? TamamlanmaTarihi { get; set; }

        // Eşzamanlı güncelleme kontrolü
        [Timestamp]
        public byte[] RowVersion { get; set; } = null!;
    }
}