using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webproglamlamaproje.DTOs;
using webproglamlamaproje.Models;
using webproglamlamaproje.Services;

namespace webproglamlamaproje.Controllers.Api
{
    [ApiController]
    [Route("api/admin")]
    [Authorize(Roles = "Admin")]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class AdminApiController : ControllerBase
    {
        private readonly RandevuServisi _randevuServisi;

        public AdminApiController(
            RandevuServisi randevuServisi)
        {
            _randevuServisi = randevuServisi;
        }

        [HttpGet("randevular")]
        public async Task<IActionResult> Randevular(
            int? klinikId,
            int? veterinerId,
            RandevuDurum? durum)
        {
            if (klinikId <= 0 || veterinerId <= 0)
            {
                return BadRequest(new
                {
                    mesaj = "Geçersiz filtre değeri."
                });
            }

            if (durum.HasValue &&
                !Enum.IsDefined(durum.Value))
            {
                return BadRequest(new
                {
                    mesaj = "Geçersiz randevu durumu."
                });
            }

            var sorgu = _randevuServisi
                .AdminRandevulari(User);

            // LINQ filtreleme
            if (klinikId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.KlinikId == klinikId.Value);
            }

            if (veterinerId.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.VeterinerId == veterinerId.Value);
            }

            if (durum.HasValue)
            {
                sorgu = sorgu.Where(r =>
                    r.Durum == durum.Value);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.BaslangicTarihi)
                .ThenByDescending(r => r.RandevuId)
                .Select(r => new RandevuDetayDto(
                    r.RandevuId,
                    r.EvcilHayvanId,
                    r.KlinikId,
                    r.VeterinerId,
                    r.HizmetId,
                    r.HizmetAdi,
                    r.BaslangicTarihi,
                    r.BitisTarihi,
                    r.SureDakika,
                    r.Ucret,
                    r.Durum.ToString()))
                .ToListAsync();

            return Ok(randevular);
        }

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
                .AdminRandevulari(User)
                .Where(r => r.RandevuId == id)
                .Select(r => new RandevuDetayDto(
                    r.RandevuId,
                    r.EvcilHayvanId,
                    r.KlinikId,
                    r.VeterinerId,
                    r.HizmetId,
                    r.HizmetAdi,
                    r.BaslangicTarihi,
                    r.BitisTarihi,
                    r.SureDakika,
                    r.Ucret,
                    r.Durum.ToString()))
                .FirstOrDefaultAsync();

            if (randevu == null)
            {
                return NotFound(new
                {
                    mesaj = "Randevu bulunamadı."
                });
            }

            return Ok(randevu);
        }
    }
}