namespace webproglamlamaproje.Services
{
    // Veteriner seçim listesi
    public record VeterinerSecenegi(
        int VeterinerId,
        string AdSoyad);

    // Uygun randevu saatleri
    public record RandevuSaatSecenegi(
        DateTime Baslangic,
        DateTime Bitis);

    // Uygun saat sorgusunun sonucu
    public record RandevuSaatSonucu(
        bool Basarili,
        string? Hata,
        IReadOnlyList<RandevuSaatSecenegi> Saatler);

    // Randevu oluşturma isteği
    public class RandevuTalebi
    {
        public int EvcilHayvanId { get; set; }

        public int KlinikId { get; set; }

        public int HizmetId { get; set; }

        public int VeterinerId { get; set; }

        public DateOnly Tarih { get; set; }

        public TimeOnly Saat { get; set; }

        public string? Aciklama { get; set; }
    }

    // Randevu oluşturma sonucu
    public record RandevuOlusturmaSonucu(
        bool Basarili,
        string? Hata,
        int? RandevuId);
}