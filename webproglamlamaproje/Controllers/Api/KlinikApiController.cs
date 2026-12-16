using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using webproglamlamaproje.DTOs;
using webproglamlamaproje.Services;
using Microsoft.EntityFrameworkCore;

namespace webproglamlamaproje.Controllers.Api
{
    [ApiController]
    [Route("api/klinik")]
    [Authorize(Roles = "Member")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class KlinikApiController : ControllerBase
    {
        private readonly RandevuServisi _randevuServisi;
        private readonly AsiTakipServisi _asiTakipServisi;

        public KlinikApiController(
            RandevuServisi randevuServisi,
            AsiTakipServisi asiTakipServisi)
        {
            _randevuServisi = randevuServisi;
            _asiTakipServisi = asiTakipServisi;
        }

        // 1. Aşı takvimi
        [HttpGet("asi-takvimi")]
        public async Task<IActionResult> AsiTakvimi(
            int hayvanId)
        {
            if (hayvanId <= 0)
            {
                return BadRequest(new
                {
                    mesaj = "Geçerli bir hayvan seçiniz."
                });
            }

            var sonuc = await _asiTakipServisi
                .UyeAsiTakvimiGetirAsync(
                    User,
                    hayvanId);

            if (sonuc == null)
            {
                return NotFound(new
                {
                    mesaj = "Evcil hayvan bulunamadı."
                });
            }

            return Ok(sonuc);
        }

        // 2. Uygun randevu saatleri
        [HttpGet("uygun-saatler")]
        public async Task<IActionResult> UygunSaatler(
            int hayvanId,
            int klinikId,
            int hizmetId,
            int veterinerId,
            DateOnly? tarih)
        {
            if (hayvanId <= 0 ||
                klinikId <= 0 ||
                hizmetId <= 0 ||
                veterinerId <= 0 ||
                !tarih.HasValue)
            {
                return BadRequest(new
                {
                    mesaj = "Randevu bilgileri eksik."
                });
            }

            var sonuc = await _randevuServisi
                .UygunSaatleriGetirAsync(
                    User,
                    hayvanId,
                    klinikId,
                    hizmetId,
                    veterinerId,
                    tarih.Value);

            if (!sonuc.Basarili)
            {
                return BadRequest(new
                {
                    mesaj = sonuc.Hata
                });
            }

            return Ok(sonuc.Saatler);
        }

        // 3. Randevu detayları
        [HttpGet("randevular/{id:int}")]
        public async Task<IActionResult> RandevuDetay(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mesaj = "Geçersiz randevu numarası."
                });
            }

            var randevu = await _randevuServisi
                .KendiRandevularim(User)
                .FirstOrDefaultAsync(r =>
                    r.RandevuId == id);

            if (randevu == null)
            {
                return NotFound(new
                {
                    mesaj = "Randevu bulunamadı."
                });
            }

            var dto = new RandevuDetayDto(
                randevu.RandevuId,
                randevu.EvcilHayvanId,
                randevu.KlinikId,
                randevu.VeterinerId,
                randevu.HizmetId,
                randevu.HizmetAdi,
                randevu.BaslangicTarihi,
                randevu.BitisTarihi,
                randevu.SureDakika,
                randevu.Ucret,
                randevu.Durum.ToString()
            );

            return Ok(dto);
        }

        // 3. Randevu oluşturma
        [HttpPost("randevu-olustur")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RandevuOlustur(
            [FromBody] RandevuOlusturDto model)
        {
            if (!ModelState.IsValid ||
                !model.Tarih.HasValue ||
                !model.Saat.HasValue)
            {
                return BadRequest(ModelState);
            }

            var talep = new RandevuTalebi
            {
                EvcilHayvanId = model.EvcilHayvanId,

                KlinikId = model.KlinikId,

                HizmetId = model.HizmetId,

                VeterinerId = model.VeterinerId,

                Tarih = model.Tarih.Value,

                Saat = model.Saat.Value,

                Aciklama = model.Aciklama
            };

            var sonuc = await _randevuServisi
                .RandevuOlusturAsync(User, talep);

            if (!sonuc.Basarili ||
                !sonuc.RandevuId.HasValue)
            {
                return BadRequest(new
                {
                    mesaj = sonuc.Hata
                });
            }

            var cevap = new RandevuSonucDto(
                sonuc.RandevuId.Value,
                "Bekliyor",
                "Randevunuz başarıyla oluşturuldu.");

            return CreatedAtAction(
               nameof(RandevuDetay),
               new { id = sonuc.RandevuId.Value },
               cevap);
        }
    }
}