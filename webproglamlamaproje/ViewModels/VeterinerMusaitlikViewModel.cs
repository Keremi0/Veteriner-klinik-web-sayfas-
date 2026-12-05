
using System.ComponentModel.DataAnnotations;

namespace webproglamlamaproje.ViewModels
{
    public class VeterinerMusaitlikViewModel
    {
        public int VeterinerId { get; set; }

        [Required]
        [EnumDataType(typeof(DayOfWeek))]
        [Display(Name = "Gün")]
        public DayOfWeek? Gun { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Başlangıç Saati")]
        public TimeOnly? BaslangicSaati { get; set; }

        [DataType(DataType.Time)]
        [Display(Name = "Bitiş Saati")]
        public TimeOnly? BitisSaati { get; set; }

        [Display(Name = "İzinli mi?")]
        public bool IzinliMi { get; set; }
    }
}
