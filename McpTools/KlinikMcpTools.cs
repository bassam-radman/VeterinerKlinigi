
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Services;
using System.Security.Claims;
using VeterinerKlinigi.Models.DTOs;
namespace VeterinerKlinigi.McpTools
{
    [McpServerToolType]
    [Authorize]
    public class KlinikMcpTools
    {
        [McpServerTool]
        [Description("Belirtilen hizmet ve tarih için veterinerlerin uygun randevu saatlerini listeler.")]
        public static async Task<string> uygun_saatler(
            [Description("Hizmet numarası, örneğin 1")]
            int hizmetId,

            [Description("Tarih, yyyy-MM-dd formatında, örneğin 2026-12-07")]
            string tarih,

            RandevuService randevuService)


        {

            if (hizmetId <= 0)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçerli bir hizmet ID giriniz."
                });
            }


            bool tarihGecerli = DateTime.TryParseExact(
                tarih,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime secilenTarih);

            if (!tarihGecerli ||
                secilenTarih.Date < DateTime.Today)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçerli ve geçmişte olmayan bir tarih giriniz."
                });
            }

            var saatler = await randevuService
                .BosSaatleriGetirAsync(
                    hizmetId,
                    secilenTarih);

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                hizmetId,
                tarih,
                uygunSaatSayisi = saatler.Count,
                saatler
            });
        }

        [McpServerTool]
        [Description("Kullanıcının kendi evcil hayvanına ait aşı kayıtlarını ve yaklaşan doz tarihlerini getirir.")]
        public static async Task<string> asi_takvimi(
            [Description("Evcil hayvan numarası, örneğin 1")]
    int evcilHayvanId,

            ClaimsPrincipal? user,
            AsiTakvimiService asiTakvimiService)
        {
            // 1. Giris yapan kullaniciyi belirle
            string? kullaniciId = user?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Kullanıcı oturumu doğrulanamadı."
                });
            }

            // 2. Hayvan numarasini kontrol et
            if (evcilHayvanId <= 0)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Geçerli bir evcil hayvan ID giriniz."
                });
            }

            // 3. Ortak servis ile kayitlari getir
            var asilar = await asiTakvimiService
                .AsiKayitlariniGetirAsync(
                    evcilHayvanId,
                    kullaniciId);

            // 4. Sahiplik kontrolu
            if (asilar == null)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Evcil hayvan bulunamadı veya erişim yetkiniz yok."
                });
            }

            // 5. Sonucu dondur
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                evcilHayvanId,
                kayitSayisi = asilar.Count,
                asilar
            });
        }

        [McpServerTool]
        [Description("Giriş yapan kullanıcının kendi evcil hayvanı için yeni veteriner randevusu oluşturur.")]
        public static async Task<string> randevu_olustur(
            [Description("Evcil hayvan numarası")]
    int evcilHayvanId,

            [Description("Veteriner numarası")]
    int veterinerId,

            [Description("Hizmet numarası")]
    int hizmetId,

            [Description("Randevu tarihi ve saati. Format: yyyy-MM-ddTHH:mm:ss")]
    string tarihSaat,

            ClaimsPrincipal? user,
            RandevuService randevuService)
        {
            // 1. Kullanici kimligi
            string? kullaniciId = user?
                .FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(kullaniciId))
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Kullanıcı oturumu doğrulanamadı."
                });
            }

            // 2. Tarih formatini kontrol et
            bool tarihGecerli = DateTime.TryParseExact(
                tarihSaat,
                "yyyy-MM-ddTHH:mm:ss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime randevuTarihi);

            if (!tarihGecerli)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = "Tarih formatı geçersiz. Örnek: 2026-12-07T14:30:00"
                });
            }

            // 3. Ortak servise gonderilecek bilgiler
            var model = new RandevuOlusturDto
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                RandevuTarihi = randevuTarihi,
                Aciklama = "MCP üzerinden oluşturuldu"
            };

            // 4. Sahiplik, musaitlik ve cakisma kontrolleri
            var (randevuId, hata) = await randevuService
                .RandevuOlusturAsync(model, kullaniciId);

            // 5. Basarisiz islem
            if (!randevuId.HasValue)
            {
                return JsonSerializer.Serialize(new
                {
                    basarili = false,
                    mesaj = hata ?? "Randevu oluşturulamadı."
                });
            }

            // 6. Basarili islem
            return JsonSerializer.Serialize(new
            {
                basarili = true,
                randevuId = randevuId.Value,
                durum = "Bekliyor",
                mesaj = "Randevu başarıyla oluşturuldu."
            });
        }

    }
}
