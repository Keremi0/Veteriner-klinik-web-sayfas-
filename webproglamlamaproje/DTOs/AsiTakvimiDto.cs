namespace webproglamlamaproje.DTOs
{
    public record AsiTakvimiDto(
        int AsiKaydiId,
        string HayvanAdi,
        string AsiAdi,
        DateOnly UygulamaTarihi,
        DateOnly? SonrakiAsiTarihi,
        string Durum);
}