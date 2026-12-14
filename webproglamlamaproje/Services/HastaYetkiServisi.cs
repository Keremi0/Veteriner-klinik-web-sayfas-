using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.Data;
using webproglamlamaproje.Models;

namespace webproglamlamaproje.Services
{
    public static class HastaYetkiServisi
    {
        // Randevu üzerinden hasta erişimi sağlayan kayıtlar
        public static IQueryable<Randevu> YetkiliRandevular(
            ApplicationDbContext context)
        {
            return context.Randevular
                .AsNoTracking()
                .Where(r =>
                    r.Durum == RandevuDurum.Onaylandi ||
                    r.Durum == RandevuDurum.Tamamlandi);
        }

        // Manuel ve otomatik hasta yetkilerini birleştir
        public static IQueryable<EvcilHayvan> YetkiliHastalar(
            ApplicationDbContext context,
            int veterinerId)
        {
            var randevular = YetkiliRandevular(context);

            return context.EvcilHayvanlar
                .AsNoTracking()
                .Where(e =>

                    context.Veterinerler.Any(v =>
                        v.VeterinerId == veterinerId &&
                        v.AktifMi)

                    &&

                    (
                        // Admin tarafından verilen manuel yetki
                        context.VeterinerHastalari.Any(vh =>
                            vh.VeterinerId == veterinerId &&
                            vh.EvcilHayvanId == e.EvcilHayvanId)

                        ||

                        // Randevu üzerinden kazanılan yetki
                        randevular.Any(r =>
                            r.VeterinerId == veterinerId &&
                            r.EvcilHayvanId == e.EvcilHayvanId)
                    ));
        }
    }
}