
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.DTOs;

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

        public async Task<List<MusaitSaatDto>> BosSaatleriGetirAsync(
            int hizmetId,
            DateTime tarih)
        {
            var sonuc = new List<MusaitSaatDto>();

            var hizmet = await _db.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Id == hizmetId && h.AktifMi);

            if (hizmet == null || hizmet.SureDakika <= 0)
                return sonuc;

            var gun = tarih.Date;

            // Bu hizmeti verebilen aktif veterinerler
            var veterinerler = await _db.VeterinerHizmetler
                .AsNoTracking()
                .Where(vh =>
                    vh.HizmetId == hizmetId &&
                    vh.Veteriner.AktifMi)
                .Select(vh => new
                {
                    vh.VeterinerId,
                    vh.Veteriner.AdSoyad
                })
                .ToListAsync();

            var hizmetSuresi =
                TimeSpan.FromMinutes(hizmet.SureDakika);

            // Randevu baslangiclarini 30 dakikalik
            // araliklarla hesapliyoruz.
            var adim = TimeSpan.FromMinutes(30);

            foreach (var veteriner in veterinerler)
            {
                var calismaSaatleri =
                    await _db.VeterinerMusaitlikler
                        .AsNoTracking()
                        .Where(m =>
                            m.VeterinerId == veteriner.VeterinerId &&
                            m.Gun == gun.DayOfWeek &&
                            m.AktifMi)
                        .ToListAsync();

                foreach (var aralik in calismaSaatleri)
                {
                    for (
                        var saat = aralik.BaslangicSaati;
                        saat + hizmetSuresi <= aralik.BitisSaati;
                        saat += adim)
                    {
                        var baslangic = gun.Add(saat);
                        var bitis = baslangic.Add(hizmetSuresi);

                        // Gecmis saatleri listeleme
                        if (baslangic <= DateTime.Now)
                            continue;

                        // Hayvan henuz secilmedi.
                        // Bu sorguda veteriner cakismasi
                        // kontrol ediliyor.
                        bool cakismaVar =
                            await CakismaVarMiAsync(
                                veteriner.VeterinerId,
                                0,
                                baslangic,
                                hizmet.SureDakika);

                        if (cakismaVar)
                            continue;

                        sonuc.Add(new MusaitSaatDto
                        {
                            VeterinerId = veteriner.VeterinerId,
                            VeterinerAdSoyad = veteriner.AdSoyad,
                            Baslangic = baslangic,
                            Bitis = bitis
                        });
                    }
                }
            }

            return sonuc
                .DistinctBy(s => new
                {
                    s.VeterinerId,
                    s.Baslangic
                })
                .OrderBy(s => s.VeterinerAdSoyad)
                .ThenBy(s => s.Baslangic)
                .ToList();
        }

    }
}
