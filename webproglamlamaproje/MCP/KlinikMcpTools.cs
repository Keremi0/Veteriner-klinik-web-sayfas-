using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using ModelContextProtocol.Server;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.MCP
{
    [McpServerToolType]
    public static class KlinikMcpTools
    {
        private static string JsonOlustur(object veri)
        {
            return JsonSerializer.Serialize(
                veri,
                new JsonSerializerOptions(
                    JsonSerializerDefaults.Web)
                {
                    WriteIndented = true
                });
        }

        private static bool YetkiliMi(
            ClaimsPrincipal? kullanici)
        {
            return
                kullanici?.Identity?.IsAuthenticated == true
                && kullanici.IsInRole("Member");
        }

        // 1. Aşı Takvimi
        [McpServerTool(Name = "asi_takvimi")]
        [Description(
            "Üyenin kendi evcil hayvanının geçmiş " +
            "ve yaklaşan aşılarını getirir.")]
        public static async Task<string> AsiTakvimi(
            AsiTakipServisi asiTakipServisi,
            ClaimsPrincipal? kullanici,

            [Description("Evcil hayvanın ID numarası")]
            int hayvanId)
        {
            if (!YetkiliMi(kullanici))
            {
                return "Erişim yetkiniz bulunmuyor.";
            }

            if (hayvanId <= 0)
            {
                return "Geçerli bir hayvan ID giriniz.";
            }

            var sonuc = await asiTakipServisi
                .UyeAsiTakvimiGetirAsync(
                    kullanici!,
                    hayvanId);

            if (sonuc == null)
            {
                return "Evcil hayvan bulunamadı.";
            }

            return JsonOlustur(sonuc);
        }

        // 2. Uygun Randevu Saatleri
        [McpServerTool(Name = "uygun_saatler")]
        [Description(
            "Seçilen hayvan, klinik, hizmet, veteriner " +
            "ve tarih için uygun randevu saatlerini getirir.")]
        public static async Task<string> UygunSaatler(
            RandevuServisi randevuServisi,
            ClaimsPrincipal? kullanici,

            [Description("Evcil hayvan ID")]
            int hayvanId,

            [Description("Klinik ID")]
            int klinikId,

            [Description("Hizmet ID")]
            int hizmetId,

            [Description("Veteriner ID")]
            int veterinerId,

            [Description("Tarih: yyyy-MM-dd")]
            string tarih)
        {
            if (!YetkiliMi(kullanici))
            {
                return "Erişim yetkiniz bulunmuyor.";
            }

            if (hayvanId <= 0 ||
                klinikId <= 0 ||
                hizmetId <= 0 ||
                veterinerId <= 0)
            {
                return "Geçersiz ID bilgileri.";
            }

            if (!DateOnly.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var randevuTarihi))
            {
                return "Tarih yyyy-MM-dd biçiminde olmalıdır.";
            }

            var sonuc = await randevuServisi
                .UygunSaatleriGetirAsync(
                    kullanici!,
                    hayvanId,
                    klinikId,
                    hizmetId,
                    veterinerId,
                    randevuTarihi);

            return JsonOlustur(sonuc);
        }

        // 3. Randevu Oluşturma
        [McpServerTool(Name = "randevu_olustur")]
        [Description(
            "Kullanıcının açık onayından sonra kendi " +
            "evcil hayvanı için Bekliyor durumunda " +
            "yeni randevu oluşturur.")]
        public static async Task<string> RandevuOlustur(
            RandevuServisi randevuServisi,
            ClaimsPrincipal? kullanici,

            [Description("Evcil hayvan ID")]
            int hayvanId,

            [Description("Klinik ID")]
            int klinikId,

            [Description("Hizmet ID")]
            int hizmetId,

            [Description("Veteriner ID")]
            int veterinerId,

            [Description("Tarih: yyyy-MM-dd")]
            string tarih,

            [Description("Saat: HH:mm")]
            string saat,

            [Description("Kullanıcı randevuyu onayladı mı?")]
            bool onay,

            [Description("İsteğe bağlı randevu açıklaması")]
            string? aciklama = null)
        {
            if (!YetkiliMi(kullanici))
            {
                return "Erişim yetkiniz bulunmuyor.";
            }

            if (!onay)
            {
                return "Randevu oluşturmak için kullanıcı onayı gereklidir.";
            }

            if (hayvanId <= 0 ||
                klinikId <= 0 ||
                hizmetId <= 0 ||
                veterinerId <= 0)
            {
                return "Geçersiz ID bilgileri.";
            }

            if (!DateOnly.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var randevuTarihi))
            {
                return "Geçersiz tarih.";
            }

            if (!TimeOnly.TryParseExact(
                saat,
                "HH:mm",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var randevuSaati))
            {
                return "Geçersiz saat. HH:mm biçimini kullanınız.";
            }

            var talep = new RandevuTalebi
            {
                EvcilHayvanId = hayvanId,

                KlinikId = klinikId,

                HizmetId = hizmetId,

                VeterinerId = veterinerId,

                Tarih = randevuTarihi,

                Saat = randevuSaati,

                Aciklama = aciklama
            };

            var sonuc = await randevuServisi
                .RandevuOlusturAsync(
                    kullanici!,
                    talep);

            if (!sonuc.Basarili)
            {
                return JsonOlustur(new
                {
                    basarili = false,
                    hata = sonuc.Hata
                });
            }

            return JsonOlustur(new
            {
                basarili = true,
                randevuId = sonuc.RandevuId,
                durum = "Bekliyor",
                mesaj = "Randevu başarıyla oluşturuldu."
            });
        }
    }
}