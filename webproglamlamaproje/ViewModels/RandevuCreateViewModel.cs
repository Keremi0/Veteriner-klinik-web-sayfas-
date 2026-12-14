using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class RandevuCreateViewModel
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Klinik seçiniz.")]
        [Display(Name = "Klinik")]
        public int KlinikId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Veteriner seçiniz.")]
        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih seçiniz.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateOnly? Tarih { get; set; }

        [Required(ErrorMessage = "Randevu saati seçiniz.")]
        [Display(Name = "Randevu Saati")]
        public TimeOnly? Saat { get; set; }

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        public string? RowVersion { get; set; }
    }
}