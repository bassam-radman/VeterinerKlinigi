
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models.DTOs;

namespace VeterinerKlinigi.Services
{
    public class AsiTakvimiService
    {
        private readonly ApplicationDbContext _db;

        public AsiTakvimiService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<List<AsiKaydiDto>?> AsiKayitlariniGetirAsync(
            int evcilHayvanId,
            string kullaniciId)
        {
            // Gecersiz istekleri reddet
            if (evcilHayvanId <= 0 ||
                string.IsNullOrWhiteSpace(kullaniciId))
            {
                return null;
            }

            // Hayvan gercekten bu kullaniciya mi ait?
            bool sahibiMi = await _db.EvcilHayvanlar
                .AsNoTracking()
                .AnyAsync(h =>
                    h.Id == evcilHayvanId &&
                    h.SahipId == kullaniciId);

            if (!sahibiMi)
            {
                // Hayvan yoksa veya baskasina aitse
                // kayitlari gosterme.
                return null;
            }

            // Asi kayitlarini DTO olarak getir
            var kayitlar = await _db.AsiKayitlari
                .AsNoTracking()
                .Where(a =>
                    a.EvcilHayvanId == evcilHayvanId)
                .OrderByDescending(a => a.YapilmaTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapilmaTarihi = a.YapilmaTarihi,
                    SonrakiDozTarihi = a.SonrakiDozTarihi,
                    Aciklama = a.Aciklama
                })
                .ToListAsync();

            // Sonraki doz durumunu hesapla
            var bugun = DateTime.Today;
            var otuzGunSonra = bugun.AddDays(30);

            foreach (var asi in kayitlar)
            {
                if (!asi.SonrakiDozTarihi.HasValue)
                {
                    asi.DozDurumu = "Planlanmadı";
                }
                else
                {
                    var sonrakiDoz =
                        asi.SonrakiDozTarihi.Value.Date;

                    if (sonrakiDoz < bugun)
                    {
                        asi.DozDurumu = "Gecikti";
                    }
                    else if (sonrakiDoz <= otuzGunSonra)
                    {
                        asi.DozDurumu = "Yaklaşıyor";
                    }
                    else
                    {
                        asi.DozDurumu = "Takvimde";
                    }
                }
            }

            return kayitlar;
        }
    }
}
