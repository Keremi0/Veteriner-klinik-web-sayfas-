using webproglamlamaproje.Models;

namespace webproglamlamaproje.ViewModels
{
    public class HastaGecmisiViewModel
    {
        public EvcilHayvan Hasta { get; set; }
            = null!;

        public List<Randevu> Muayeneler { get; set; }
            = new();

        public List<AsiKaydi> AsiKayitlari { get; set; }
            = new();
    }
}