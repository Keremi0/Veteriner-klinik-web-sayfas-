
using System.ComponentModel.DataAnnotations;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.ViewModels
{
    public class EvcilHayvanCreateViewModel
    {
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

        [Required(ErrorMessage = "Cinsiyet seçiniz.")]
        [EnumDataType(typeof(HayvanCinsiyet))]
        [Display(Name = "Cinsiyet")]
        public HayvanCinsiyet? Cinsiyet { get; set; }

        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateOnly? DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo bilgisi zorunludur.")]
        [RegularExpression(
            @"^[0-9]{1,5}([.,][0-9]{1,3})?$",
            ErrorMessage = "Geçerli bir kilo değeri giriniz.")]
        [Display(Name = "Kilo (kg)")]
        public string Kilo { get; set; } = string.Empty;
    }
}
