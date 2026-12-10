
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class VeterinerHasta
    {
        public int VeterinerId { get; set; }

        [ValidateNever]
        public Veteriner Veteriner { get; set; } = null!;

        public int EvcilHayvanId { get; set; }

        [ValidateNever]
        public EvcilHayvan EvcilHayvan { get; set; } = null!;

        public DateTime YetkiTarihi { get; set; }
            = DateTime.UtcNow;
    }
}
