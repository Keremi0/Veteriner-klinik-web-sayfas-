namespace webproglamlamaproje.DTOs
{
    public record RandevuDetayDto(
        int RandevuId,
        int EvcilHayvanId,
        int KlinikId,
        int VeterinerId,
        int HizmetId,
        string HizmetAdi,
        DateTime BaslangicTarihi,
        DateTime BitisTarihi,
        int SureDakika,
        decimal Ucret,
        string Durum
    );
}