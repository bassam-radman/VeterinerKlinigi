
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/evcilhayvanlar")]
    public class AsiTakvimiApiController : ControllerBase
    {
        private readonly AsiTakvimiService _asiTakvimiService;

        public AsiTakvimiApiController(
            AsiTakvimiService asiTakvimiService)
        {
            _asiTakvimiService = asiTakvimiService;
        }

        [HttpGet("{id:int}/asilar")]
        public async Task<ActionResult<List<AsiKaydiDto>>>
            GetAsilar(int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    mesaj = "Geçerli bir hayvan ID giriniz."
                });
            }

            // Kimlik bilgisi URL'den degil,
            // giris yapan kullanicidan alinir.
            var kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(kullaniciId))
            {
                return Unauthorized();
            }

            // Ortak servis katmanindan asilari getir.
            var kayitlar = await _asiTakvimiService
                .AsiKayitlariniGetirAsync(
                    id,
                    kullaniciId);

            // Hayvan yoksa veya baska kullaniciya aitse
            // bilgilerini gosterme.
            if (kayitlar == null)
            {
                return NotFound(new
                {
                    mesaj = "Evcil hayvan bulunamadı veya bu kayıtlara erişiminiz yok."
                });
            }

            return Ok(kayitlar);
        }
    }
}
