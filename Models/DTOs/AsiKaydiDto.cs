
namespace VeterinerKlinigi.Models.DTOs
{
    public class AsiKaydiDto
    {
        public int Id { get; set; }

        public string AsiAdi { get; set; } = "";

        public DateTime YapilmaTarihi { get; set; }

        public DateTime? SonrakiDozTarihi { get; set; }

        public string? Aciklama { get; set; }

        public string DozDurumu { get; set; } = "";
    }
}
