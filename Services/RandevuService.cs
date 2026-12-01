
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class RandevuService
    {
        private readonly ApplicationDbContext _db;

        public RandevuService(ApplicationDbContext db)
        {
            _db = db;
        }

        // Veterinerin calisma saatlerini kontrol eder.
        public async Task<bool> CalismaSaatineUyuyorMuAsync(
            int veterinerId,
            int hizmetId,
            DateTime randevuTarihi)
        {
            var hizmet = await _db.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Id == hizmetId && h.AktifMi);

            if (hizmet == null || hizmet.SureDakika <= 0)
                return false;

            var saatler = await _db.VeterinerMusaitlikler
                .AsNoTracking()
                .Where(m =>
                    m.VeterinerId == veterinerId &&
                    m.Gun == randevuTarihi.DayOfWeek &&
                    m.AktifMi)
                .ToListAsync();

            var baslangic = randevuTarihi.TimeOfDay;

            var bitis = baslangic.Add(
                TimeSpan.FromMinutes(hizmet.SureDakika));

            return saatler.Any(m =>
                baslangic >= m.BaslangicSaati &&
                bitis <= m.BitisSaati);
        }

        // Veteriner veya hayvan icin cakisan
        // baska bir randevu olup olmadigini kontrol eder.

        public async Task<bool> CakismaVarMiAsync(
            int veterinerId,
            int evcilHayvanId,
            DateTime randevuTarihi,
            int sureDakika,
            int haricTutulacakRandevuId = 0)

        {
            if (sureDakika <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(sureDakika));

            var gunBaslangici = randevuTarihi.Date;
            var gunBitisi = gunBaslangici.AddDays(1);


            var mevcutRandevular = await _db.Randevular
                .AsNoTracking()
                .Where(r =>
                    r.Id != haricTutulacakRandevuId &&
                    (r.VeterinerId == veterinerId ||
                     r.EvcilHayvanId == evcilHayvanId) &&
                    r.RandevuTarihi >= gunBaslangici &&
                    r.RandevuTarihi < gunBitisi &&
                    r.Durum != RandevuDurumu.Reddedildi &&
                    r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();


            var yeniBitis = randevuTarihi
                .AddMinutes(sureDakika);

            return mevcutRandevular.Any(r =>
                randevuTarihi <
                    r.RandevuTarihi.AddMinutes(r.SureDakika) &&
                yeniBitis > r.RandevuTarihi);
        }
    }
}
