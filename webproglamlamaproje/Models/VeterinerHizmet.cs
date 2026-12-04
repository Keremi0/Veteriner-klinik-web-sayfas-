
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace webproglamlamaproje.Models
{
    public class VeterinerHizmet
    {
        public int VeterinerId { get; set; }

        [ValidateNever]
        public Veteriner Veteriner { get; set; } = null!;

        public int HizmetId { get; set; }

        [ValidateNever]
        public Hizmet Hizmet { get; set; } = null!;
    }
}
