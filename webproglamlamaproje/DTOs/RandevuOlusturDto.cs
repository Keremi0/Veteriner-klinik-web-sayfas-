using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.DTOs
{
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue)]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue)]
        public int KlinikId { get; set; }

        [Range(1, int.MaxValue)]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue)]
        public int VeterinerId { get; set; }

        [Required]
        public DateOnly? Tarih { get; set; }

        [Required]
        public TimeOnly? Saat { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }
    }
}