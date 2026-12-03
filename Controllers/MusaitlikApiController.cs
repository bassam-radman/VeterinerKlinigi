
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.DTOs;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [ApiController]
    [Route("api/musaitlik")]
    [Authorize]
    public class MusaitlikApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly RandevuService _randevuService;

        public MusaitlikApiController(
            ApplicationDbContext db,
            RandevuService randevuService)
        {
            _db = db;
            _randevuService = randevuService;
        }

        [HttpGet]
        public async Task<ActionResult<List<MusaitSaatDto>>> Get(
            [FromQuery] int? hizmetId,
            [FromQuery] DateTime? tarih)
        {
            // Parametre kontrolu
            if (!hizmetId.HasValue || hizmetId.Value <= 0)
            {
                return BadRequest(new
                {
                    mesaj = "Geçerli bir hizmetId giriniz."
                });
            }

            if (!tarih.HasValue)
            {
                return BadRequest(new
                {
                    mesaj = "Tarih zorunludur."
                });
            }

            if (tarih.Value.Date < DateTime.Today)
            {
                return BadRequest(new
                {
                    mesaj = "Geçmiş tarihler sorgulanamaz."
                });
            }

            // Hizmet var mi?
            bool hizmetVar = await _db.Hizmetler
                .AsNoTracking()
                .AnyAsync(h =>
                    h.Id == hizmetId.Value &&
                    h.AktifMi);

            if (!hizmetVar)
            {
                return NotFound(new
                {
                    mesaj = "Hizmet bulunamadı."
                });
            }

            // Ortak servis katmanini kullan
            var bosSaatler = await _randevuService
                .BosSaatleriGetirAsync(
                    hizmetId.Value,
                    tarih.Value.Date);

            return Ok(bosSaatler);
        }
    }
}
