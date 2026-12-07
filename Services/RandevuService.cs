
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Models.DTOs;
using System.Security.Claims;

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

        public async Task<bool> GelecekRandevularKorunuyorMuAsync(
            int veterinerId,
            DayOfWeek gun,
            int degisenSaatId,
            VeterinerMusaitlik? yeniSaat)
        {
            // Degistirilen kayit haricindeki aktif saatleri getir.
            var mevcutSaatler = await _db.VeterinerMusaitlikler
                .AsNoTracking()
                .Where(m =>
                    m.VeterinerId == veterinerId &&
                    m.Gun == gun &&
                    m.AktifMi &&
                    m.Id != degisenSaatId)
                .Select(m => new
                {
                    m.BaslangicSaati,
                    m.BitisSaati
                })
                .ToListAsync();

            var araliklar = mevcutSaatler
                .Select(m => (
                    Baslangic: m.BaslangicSaati,
                    Bitis: m.BitisSaati))
                .ToList();

            // Duzenlemede yeni saat bu veteriner ve gun icinse ekle.
            if (yeniSaat != null &&
                yeniSaat.AktifMi &&
                yeniSaat.VeterinerId == veterinerId &&
                yeniSaat.Gun == gun)
            {
                araliklar.Add((
                    yeniSaat.BaslangicSaati,
                    yeniSaat.BitisSaati));
            }

            // Gelecekteki gecerli randevulari getir.
            var randevular = await _db.Randevular
                .AsNoTracking()
                .Where(r =>
                    r.VeterinerId == veterinerId &&
                    r.RandevuTarihi >= DateTime.Now &&
                    r.Durum != RandevuDurumu.IptalEdildi &&
                    r.Durum != RandevuDurumu.Reddedildi)
                .Select(r => new
                {
                    r.RandevuTarihi,
                    r.SureDakika
                })
                .ToListAsync();

            // Her randevu bir aktif calisma araligina sigmali.
            foreach (var randevu in randevular)
            {
                if (randevu.RandevuTarihi.DayOfWeek != gun)
                    continue;

                if (randevu.SureDakika <= 0)
                    return false;

                var baslangic = randevu.RandevuTarihi.TimeOfDay;

                var bitis = baslangic.Add(
                    TimeSpan.FromMinutes(randevu.SureDakika));

                bool saatUygun = araliklar.Any(a =>
                    baslangic >= a.Baslangic &&
                    bitis <= a.Bitis);

                if (!saatUygun)
                    return false;
            }

            return true;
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


        public async Task<(int? RandevuId, string? Hata)>
            RandevuOlusturAsync(
                RandevuOlusturDto model,
                string kullaniciId)
        {
            // Normal kullanici: hayvan sahipligi zorunlu.
            return await RandevuOlusturTemelAsync(
                model,
                kullaniciId,
                adminMi: false);
        }

        public async Task<(int? RandevuId, string? Hata)>
            RandevuOlusturAdminAsync(
                RandevuOlusturDto model,
                ClaimsPrincipal kullanici)
        {
            // Admin yetkisini sunucudaki dogrulanmis
            // kullanici kimliginden kontrol et.
            if (kullanici.Identity?.IsAuthenticated != true ||
                !kullanici.IsInRole("Admin"))
            {
                return (null, "Yönetici yetkisi gerekli.");
            }

            string? kullaniciId = kullanici
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return (null, "Kullanıcı oturumu bulunamadı.");
            }

            // Admin: farkli kullanicilarin hayvanlari
            // icin de randevu olusturabilir.
            return await RandevuOlusturTemelAsync(
                model,
                kullaniciId,
                adminMi: true);
        }




        private async Task<(int? RandevuId, string? Hata)>
    RandevuOlusturTemelAsync(
        RandevuOlusturDto model,
        string kullaniciId,
        bool adminMi)
        {
            // 1. Kullanici kontrolu
            if (string.IsNullOrWhiteSpace(kullaniciId))
                return (null, "Kullanıcı oturumu bulunamadı.");

            if (model.EvcilHayvanId <= 0 ||
                model.VeterinerId <= 0 ||
                model.HizmetId <= 0)
            {
                return (null, "Geçersiz randevu bilgileri.");
            }

            // 2. Tarih kontrolu
            if (model.RandevuTarihi <= DateTime.Now)
                return (null, "Randevu tarihi gelecekte olmalıdır.");

            bool hayvanSahibiMi = await _db.EvcilHayvanlar
                .AsNoTracking()
                .AnyAsync(h =>
                    h.Id == model.EvcilHayvanId &&
                    h.AktifMi &&
                    (adminMi || h.SahipId == kullaniciId));

            if (!hayvanSahibiMi)
            {
                return (null,
                    "Evcil hayvan bulunamadı veya size ait değil.");
            }

            // 4. Veteriner kontrolu
            bool veterinerVar = await _db.Veterinerler
                .AsNoTracking()
                .AnyAsync(v =>
                    v.Id == model.VeterinerId &&
                    v.AktifMi);

            if (!veterinerVar)
                return (null, "Veteriner bulunamadı.");

            // 5. Hizmet kontrolu
            var hizmet = await _db.Hizmetler
                .AsNoTracking()
                .FirstOrDefaultAsync(h =>
                    h.Id == model.HizmetId &&
                    h.AktifMi);

            if (hizmet == null ||
                hizmet.SureDakika <= 0 ||
                hizmet.SureDakika > 480)
            {
                return (null, "Geçerli bir hizmet bulunamadı.");
            }

            // 6. Veteriner bu hizmeti verebiliyor mu?
            bool hizmetYetkisi = await _db.VeterinerHizmetler
                .AsNoTracking()
                .AnyAsync(vh =>
                    vh.VeterinerId == model.VeterinerId &&
                    vh.HizmetId == model.HizmetId);

            if (!hizmetYetkisi)
            {
                return (null,
                    "Seçilen veteriner bu hizmeti vermiyor.");
            }

            // 7. Calisma saati kontrolu
            bool uygunSaat = await CalismaSaatineUyuyorMuAsync(
                model.VeterinerId,
                model.HizmetId,
                model.RandevuTarihi);

            if (!uygunSaat)
            {
                return (null,
                    "Randevu veterinerin çalışma saatlerine uymuyor.");
            }

            // 8. Randevu cakisma kontrolu
            bool cakismaVar = await CakismaVarMiAsync(
                model.VeterinerId,
                model.EvcilHayvanId,
                model.RandevuTarihi,
                hizmet.SureDakika);

            if (cakismaVar)
            {
                return (null,
                    "Bu saatte veterinerin veya hayvanın başka randevusu var.");
            }


            // 9. Randevuyu olustur
            var randevu = new Randevu
            {
                EvcilHayvanId = model.EvcilHayvanId,
                VeterinerId = model.VeterinerId,
                HizmetId = model.HizmetId,
                RandevuTarihi = model.RandevuTarihi,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Aciklama = model.Aciklama,
                Durum = RandevuDurumu.Bekliyor,
                OlusturulmaTarihi = DateTime.UtcNow
            };

            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return (randevu.Id, null);
        }


    }
}
