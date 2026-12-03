
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.DTOs;

namespace VeterinerKlinigi.Controllers
{
    [ApiController]
    [Route("api/veterinerler")]
    [Authorize]
    public class VeterinerlerApiController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public VeterinerlerApiController(
            ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]

        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Get(
    [FromQuery] string? uzmanlik)
        {
            var sorgu = _db.Veterinerler
                .AsNoTracking()
                .Where(v => v.AktifMi);

            // Uzmanlik filtresi girilmisse uygula.
            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                uzmanlik = uzmanlik.Trim();

                if (uzmanlik.Length > 100)
                {
                    return BadRequest(new
                    {
                        mesaj = "Uzmanlık araması çok uzun."
                    });
                }

                sorgu = sorgu.Where(v =>
                    v.UzmanlikAlani.Contains(uzmanlik));
            }

            var veterinerler = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani
                })
                .ToListAsync();

            return Ok(veterinerler);
        }

    }
}
