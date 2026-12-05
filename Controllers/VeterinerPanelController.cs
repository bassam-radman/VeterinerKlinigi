
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Veteriner")]
    public class VeterinerPanelController : Controller
    {
        private readonly ApplicationDbContext _db;

        public VeterinerPanelController(
            ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // 1. Giris yapan kullanicinin kimligi
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // 2. Kullaniciya bagli veterineri bul
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // 3. Yalnizca kendi randevularini getir
            var randevular = await _db.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Hizmet)
                .Where(r =>
                    r.VeterinerId == veteriner.Id)
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            // 4. Veteriner adini View'a gonder
            ViewBag.VeterinerAdi = veteriner.AdSoyad;

            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DurumGuncelle(
            int id,
            RandevuDurumu yeniDurum)
        {
            // 1. Giris yapan kullaniciyi belirle
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // 2. Kullaniciya bagli veterineri bul
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // 3. Yalnizca bu veterinere ait randevuyu bul
            var randevu = await _db.Randevular
                .FirstOrDefaultAsync(r =>
                    r.Id == id &&
                    r.VeterinerId == veteriner.Id);

            if (randevu == null)
                return NotFound();

            // 4. Yalnizca onaylama ve reddetmeye izin ver
            if (yeniDurum != RandevuDurumu.Onaylandi &&
                yeniDurum != RandevuDurumu.Reddedildi)
            {
                TempData["HataMesaji"] =
                    "Bu durum değişikliğine izin verilmiyor.";

                return RedirectToAction(nameof(Index));
            }

            // 5. Randevu bekliyor durumunda olmali
            if (randevu.Durum != RandevuDurumu.Bekliyor)
            {
                TempData["HataMesaji"] =
                    "Yalnızca bekleyen randevular " +
                    "onaylanabilir veya reddedilebilir.";

                return RedirectToAction(nameof(Index));
            }

            // 6. Randevuyu guncelle
            randevu.Durum = yeniDurum;

            await _db.SaveChangesAsync();

            TempData["BasariMesaji"] =
                yeniDurum == RandevuDurumu.Onaylandi
                    ? "Randevu başarıyla onaylandı."
                    : "Randevu reddedildi.";

            return RedirectToAction(nameof(Index));


        }

        [HttpGet]
        public async Task<IActionResult> MuayeneKayitlari()
        {
            // Giris yapan veteriner kullanicisi
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // Hesaba bagli aktif veterineri bul
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // Sadece kendi muayene kayitlarini getir
            var kayitlar = await _db.MuayeneKayitlari
                .AsNoTracking()
                .Include(m => m.Randevu)
                    .ThenInclude(r => r.EvcilHayvan)
                .Where(m =>
                    m.Randevu.VeterinerId == veteriner.Id)
                .OrderByDescending(m => m.KayitTarihi)
                .ToListAsync();

            ViewBag.VeterinerAdi = veteriner.AdSoyad;

            return View(kayitlar);
        }

        [HttpGet]
        public async Task<IActionResult> MuayeneOlustur()
        {
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // Sadece tamamlanan ve muayene kaydi
            // bulunmayan kendi randevularini getir.
            var randevular = await _db.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)
                .Where(r =>
                    r.VeterinerId == veteriner.Id &&
                    r.Durum == RandevuDurumu.Tamamlandi &&
                    r.RandevuTarihi <= DateTime.Now &&
                    !_db.MuayeneKayitlari.Any(m =>
                        m.RandevuId == r.Id))
                .OrderByDescending(r => r.RandevuTarihi)
                .ToListAsync();

            ViewBag.Randevular = randevular;

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneOlustur(
            int randevuId,
            string? bulgular,
            string? teshis,
            string? tedavi,
            string? hekimNotu)
        {
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // 1. Veteriner kimligini dogrula.
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // 2. Girilen bilgileri dogrula.
            if (string.IsNullOrWhiteSpace(bulgular) ||
                bulgular.Length > 2000 ||
                teshis?.Length > 1000 ||
                tedavi?.Length > 2000 ||
                hekimNotu?.Length > 2000)
            {
                TempData["HataMesaji"] =
                    "Muayene bilgilerini kontrol ediniz.";

                return RedirectToAction(nameof(MuayeneOlustur));
            }

            // 3. Randevu bu veterinere ait ve
            // tamamlanmis olmali.
            bool gecerliRandevu = await _db.Randevular
                .AnyAsync(r =>
                    r.Id == randevuId &&
                    r.VeterinerId == veteriner.Id &&
                    r.Durum == RandevuDurumu.Tamamlandi &&
                    r.RandevuTarihi <= DateTime.Now);

            if (!gecerliRandevu)
                return NotFound();

            // 4. Ayni randevu icin ikinci kaydi engelle.
            bool kayitVar = await _db.MuayeneKayitlari
                .AnyAsync(m => m.RandevuId == randevuId);

            if (kayitVar)
            {
                TempData["HataMesaji"] =
                    "Bu randevu için muayene kaydı zaten var.";

                return RedirectToAction(nameof(MuayeneOlustur));
            }

            // 5. Kaydi olustur.
            var muayene = new MuayeneKaydi
            {
                RandevuId = randevuId,
                Bulgular = bulgular.Trim(),
                Teshis = teshis?.Trim(),
                Tedavi = tedavi?.Trim(),
                HekimNotu = hekimNotu?.Trim(),
                KayitTarihi = DateTime.UtcNow
            };

            _db.MuayeneKayitlari.Add(muayene);

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["HataMesaji"] =
                    "Muayene kaydı oluşturulamadı. " +
                    "Aynı randevu için kayıt bulunabilir.";

                return RedirectToAction(nameof(MuayeneOlustur));
            }

            TempData["BasariMesaji"] =
                "Muayene kaydı başarıyla oluşturuldu.";

            return RedirectToAction(nameof(MuayeneKayitlari));
        }

        [HttpGet]
        public async Task<IActionResult> MuayeneDuzenle(int id)
        {
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // Giris yapan veterineri bul
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // Yalnizca kendi muayene kaydini getir
            var kayit = await _db.MuayeneKayitlari
                .AsNoTracking()
                .Include(m => m.Randevu)
                    .ThenInclude(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(m =>
                    m.Id == id &&
                    m.Randevu.VeterinerId == veteriner.Id);

            if (kayit == null)
                return NotFound();

            return View(kayit);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MuayeneDuzenle(
            int id,
            string? bulgular,
            string? teshis,
            string? tedavi,
            string? hekimNotu)
        {
            string? kullaniciId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(kullaniciId))
                return Challenge();

            // 1. Giris yapan veterineri bul.
            var veteriner = await _db.Veterinerler
                .AsNoTracking()
                .FirstOrDefaultAsync(v =>
                    v.KullaniciId == kullaniciId &&
                    v.AktifMi);

            if (veteriner == null)
                return Forbid();

            // 2. Yalnizca kendi muayene kaydini bul.
            var kayit = await _db.MuayeneKayitlari
                .Include(m => m.Randevu)
                .FirstOrDefaultAsync(m =>
                    m.Id == id &&
                    m.Randevu.VeterinerId == veteriner.Id);

            if (kayit == null)
                return NotFound();

            // 3. Form bilgilerini dogrula.
            bulgular = bulgular?.Trim();
            teshis = teshis?.Trim();
            tedavi = tedavi?.Trim();
            hekimNotu = hekimNotu?.Trim();

            if (string.IsNullOrWhiteSpace(bulgular) ||
                bulgular.Length > 2000 ||
                teshis?.Length > 1000 ||
                tedavi?.Length > 2000 ||
                hekimNotu?.Length > 2000)
            {
                TempData["HataMesaji"] =
                    "Muayene bilgilerini kontrol ediniz.";

                return RedirectToAction(
                    nameof(MuayeneDuzenle),
                    new { id });
            }

            // 4. Izin verilen alanlari guncelle.
            kayit.Bulgular = bulgular;
            kayit.Teshis = teshis;
            kayit.Tedavi = tedavi;
            kayit.HekimNotu = hekimNotu;

            await _db.SaveChangesAsync();

            TempData["BasariMesaji"] =
                "Muayene kaydı başarıyla güncellendi.";

            return RedirectToAction(
                nameof(MuayeneKayitlari));
        }


    }
}
