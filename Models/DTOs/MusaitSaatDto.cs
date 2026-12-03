
namespace VeterinerKlinigi.Models.DTOs
{
    public class MusaitSaatDto
    {
        public int VeterinerId { get; set; }

        public string VeterinerAdSoyad { get; set; }
            = string.Empty;

        public DateTime Baslangic { get; set; }

        public DateTime Bitis { get; set; }
    }
}
