using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class MuayeneViewModel
    {
        [Required(ErrorMessage =
            "Muayene notu girmeniz gerekiyor.")]

        [StringLength(2000, ErrorMessage =
            "Muayene notu en fazla 2000 karakter olabilir.")]

        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; }
            = string.Empty;

        [Required]
        public string RowVersion { get; set; }
            = string.Empty;
    }
}