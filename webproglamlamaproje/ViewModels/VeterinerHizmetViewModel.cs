
namespace webproglamlamaproje.ViewModels
{
    public class VeterinerHizmetViewModel
    {
        public int VeterinerId { get; set; }

        public string VeterinerAdi { get; set; }
            = string.Empty;

        public string KlinikAdi { get; set; }
            = string.Empty;

        public List<HizmetSecenekViewModel> Hizmetler
        { get; set; } = new();
    }

    public class HizmetSecenekViewModel
    {
        public int HizmetId { get; set; }

        public string HizmetAdi { get; set; }
            = string.Empty;

        public decimal Ucret { get; set; }

        public int SureDakika { get; set; }

        public bool AktifMi { get; set; }

        public bool Secili { get; set; }
    }
}
