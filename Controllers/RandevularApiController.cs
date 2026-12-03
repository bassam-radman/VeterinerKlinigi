
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/randevular")]
    public class RandevularApiController : ControllerBase
    {
        private readonly RandevuService _randevuService;
        private readonly IAntiforgery _antiforgery;

        public RandevularApiController(
            RandevuService randevuService,
            IAntiforgery antiforgery)
        {
            _randevuService = randevuService;
            _antiforgery = antiforgery;
        }

        // Tarayicidan guvenli POST istegi
        // gonderebilmek icin CSRF token.
        [HttpGet("csrf")]
        public IActionResult GetCsrf()
        {
            var tokenlar = _antiforgery
                .GetAndStoreTokens(HttpContext);

            return Ok(new
            {
                token = tokenlar.RequestToken
            });
        }

        // POST /api/randevular
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [FromBody] RandevuOlusturDto model)
        {
            var kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Unauthorized();

            // Ortak servis katmani
            var (randevuId, hata) = await _randevuService
                .RandevuOlusturAsync(model, kullaniciId);

            if (randevuId.HasValue)
            {
                return StatusCode(
                    StatusCodes.Status201Created,
                    new
                    {
                        id = randevuId.Value,
                        mesaj = "Randevu başarıyla oluşturuldu.",
                        durum = "Bekliyor"
                    });
            }

            // Baska kullanicinin hayvanini gizle.
            if (hata ==
                "Evcil hayvan bulunamadı veya size ait değil.")
            {
                return NotFound(new
                {
                    mesaj = "Evcil hayvan bulunamadı."
                });
            }

            // Cakisan randevu
            if (hata ==
                "Bu saatte veterinerin veya hayvanın başka randevusu var.")
            {
                return Conflict(new
                {
                    mesaj = hata
                });
            }

            // Diger is kurali hatalari
            return BadRequest(new
            {
                mesaj = hata ?? "Randevu oluşturulamadı."
            });
        }
    }
}
