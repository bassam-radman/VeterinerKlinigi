
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerMusaitliklerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly RandevuService _randevuService;

        public VeterinerMusaitliklerController(
            ApplicationDbContext context,
            RandevuService randevuService)
        {
            _context = context;
            _randevuService = randevuService;
        }

        // Calisma saatlerini listele
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var musaitlikler = await _context
                .VeterinerMusaitlikler
                .Include(m => m.Veteriner)
                .AsNoTracking()
                .OrderBy(m => m.Veteriner.AdSoyad)
                .ThenBy(m => m.Gun)
                .ToListAsync();

            return View(musaitlikler);
        }

        // Yeni calisma saati formu
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Where(v => v.AktifMi)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            ViewBag.Veterinerler = new SelectList(
                veterinerler, "Id", "AdSoyad");

            var model = new VeterinerMusaitlik
            {
                Gun = DayOfWeek.Monday,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(17, 0, 0),
                AktifMi = true
            };

            return View(model);
        }

        // Yeni calisma saati kaydet
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati,AktifMi")]
            VeterinerMusaitlik model)
        {
            ModelState.Remove(
                nameof(VeterinerMusaitlik.Veteriner));

            if (!Enum.IsDefined(typeof(DayOfWeek), model.Gun))
            {
                ModelState.AddModelError(
                    nameof(model.Gun),
                    "Gecerli bir gun seciniz.");
            }

            if (model.BaslangicSaati < TimeSpan.Zero ||
                model.BitisSaati > TimeSpan.FromHours(24) ||
                model.BitisSaati <= model.BaslangicSaati)
            {
                ModelState.AddModelError(
                    nameof(model.BitisSaati),
                    "Bitis saati baslangictan sonra olmalidir.");
            }

            bool veterinerVar = await _context.Veterinerler
                .AnyAsync(v =>
                    v.Id == model.VeterinerId &&
                    v.AktifMi);

            if (!veterinerVar)
            {
                ModelState.AddModelError(
                    nameof(model.VeterinerId),
                    "Aktif bir veteriner seciniz.");
            }

            // Cakisma kontrolu
            if (ModelState.IsValid && model.AktifMi)
            {
                var mevcutSaatler = await _context
                    .VeterinerMusaitlikler
                    .Where(m =>
                        m.VeterinerId == model.VeterinerId &&
                        m.Gun == model.Gun &&
                        m.AktifMi)
                    .ToListAsync();

                bool cakismaVar = mevcutSaatler.Any(m =>
                    model.BaslangicSaati < m.BitisSaati &&
                    model.BitisSaati > m.BaslangicSaati);

                if (cakismaVar)
                {
                    ModelState.AddModelError(
                        nameof(model.BaslangicSaati),
                        "Bu saat araliginda veterinerin " +
                        "baska bir calisma kaydi var.");
                }
            }

            if (!ModelState.IsValid)
            {
                var veterinerler = await _context.Veterinerler
                    .AsNoTracking()
                    .Where(v => v.AktifMi)
                    .OrderBy(v => v.AdSoyad)
                    .ToListAsync();

                ViewBag.Veterinerler = new SelectList(
                    veterinerler,
                    "Id",
                    "AdSoyad",
                    model.VeterinerId);

                return View(model);
            }

            _context.VeterinerMusaitlikler.Add(model);

            await _context.SaveChangesAsync();

            TempData["BasariMesaji"] =
                "Calisma saati basariyla eklendi.";

            return RedirectToAction(nameof(Index));
        }

        // GET Edit: Yalnizca formu acar
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var kayit = await _context.VeterinerMusaitlikler
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (kayit == null)
                return NotFound();

            var veterinerler = await _context.Veterinerler
                .AsNoTracking()
                .Where(v =>
                    v.AktifMi ||
                    v.Id == kayit.VeterinerId)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            ViewBag.Veterinerler = new SelectList(
                veterinerler,
                "Id",
                "AdSoyad",
                kayit.VeterinerId);

            return View(kayit);
        }

        // POST Edit: Degisiklikleri kaydeder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati,AktifMi")]
            VeterinerMusaitlik model)
        {
            if (id != model.Id)
                return BadRequest();

            ModelState.Remove(
                nameof(VeterinerMusaitlik.Veteriner));

            if (!Enum.IsDefined(typeof(DayOfWeek), model.Gun))
            {
                ModelState.AddModelError(
                    nameof(model.Gun),
                    "Gecerli bir gun seciniz.");
            }

            if (model.BaslangicSaati < TimeSpan.Zero ||
                model.BitisSaati > TimeSpan.FromHours(24) ||
                model.BitisSaati <= model.BaslangicSaati)
            {
                ModelState.AddModelError(
                    nameof(model.BitisSaati),
                    "Bitis saati baslangictan sonra olmalidir.");
            }

            bool veterinerVar = await _context.Veterinerler
                .AnyAsync(v =>
                    v.Id == model.VeterinerId &&
                    v.AktifMi);

            if (!veterinerVar)
            {
                ModelState.AddModelError(
                    nameof(model.VeterinerId),
                    "Aktif bir veteriner seciniz.");
            }

            // Diger saatlerle cakisma kontrolu
            if (ModelState.IsValid && model.AktifMi)
            {
                var digerKayitlar = await _context
                    .VeterinerMusaitlikler
                    .Where(m =>
                        m.Id != id &&
                        m.VeterinerId == model.VeterinerId &&
                        m.Gun == model.Gun &&
                        m.AktifMi)
                    .ToListAsync();

                bool cakismaVar = digerKayitlar.Any(m =>
                    model.BaslangicSaati < m.BitisSaati &&
                    model.BitisSaati > m.BaslangicSaati);

                if (cakismaVar)
                {
                    ModelState.AddModelError(
                        nameof(model.BaslangicSaati),
                        "Bu saat araliginda baska bir " +
                        "calisma kaydi bulunuyor.");
                }
            }

            if (!ModelState.IsValid)
            {
                var veterinerler = await _context.Veterinerler
                    .AsNoTracking()
                    .Where(v =>
                        v.AktifMi ||
                        v.Id == model.VeterinerId)
                    .OrderBy(v => v.AdSoyad)
                    .ToListAsync();

                ViewBag.Veterinerler = new SelectList(
                    veterinerler,
                    "Id",
                    "AdSoyad",
                    model.VeterinerId);

                return View(model);
            }

            var kayit = await _context.VeterinerMusaitlikler
                .FindAsync(id);

            if (kayit == null)
                return NotFound();

            // Gelecekteki randevulari koru
            bool randevularKorunuyor =
                await _randevuService.GelecekRandevularKorunuyorMuAsync(
                    kayit.VeterinerId,
                    kayit.Gun,
                    kayit.Id,
                    model);

            if (!randevularKorunuyor)
            {
                TempData["HataMesaji"] =
                    "Bu çalışma saati değişikliği mevcut " +
                    "gelecek randevuları çalışma saatleri dışında bırakıyor.";

                return RedirectToAction(nameof(Index));
            }

            kayit.VeterinerId = model.VeterinerId;
            kayit.Gun = model.Gun;
            kayit.BaslangicSaati = model.BaslangicSaati;
            kayit.BitisSaati = model.BitisSaati;
            kayit.AktifMi = model.AktifMi;

            await _context.SaveChangesAsync();

            TempData["BasariMesaji"] =
                "Calisma saati basariyla guncellendi.";

            return RedirectToAction(nameof(Index));
        }

        // Silme onay sayfasi
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await _context.VeterinerMusaitlikler
                .Include(m => m.Veteriner)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (kayit == null)
                return NotFound();

            return View(kayit);
        }

        // Calisma saati silme islemi
        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var kayit = await _context.VeterinerMusaitlikler
                .FindAsync(id);

            if (kayit == null)
                return NotFound();

            // Silme sonrasi randevulari kontrol et
            bool randevularKorunuyor =
                await _randevuService.GelecekRandevularKorunuyorMuAsync(
                    kayit.VeterinerId,
                    kayit.Gun,
                    kayit.Id,
                    null);

            if (!randevularKorunuyor)
            {
                TempData["HataMesaji"] =
                    "Bu çalışma saati silinemez. " +
                    "Gelecekteki randevular bu çalışma saatine bağlı.";

                return RedirectToAction(nameof(Index));
            }

            _context.VeterinerMusaitlikler.Remove(kayit);

            await _context.SaveChangesAsync();

            TempData["BasariMesaji"] =
                "Calisma saati basariyla silindi.";

            return RedirectToAction(nameof(Index));
        }
    }
}
