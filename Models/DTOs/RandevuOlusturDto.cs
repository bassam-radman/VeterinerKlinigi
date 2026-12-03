
using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models.DTOs
{
    public class RandevuOlusturDto
    {
        [Range(1, int.MaxValue,
            ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
        public int EvcilHayvanId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Geçerli bir veteriner seçiniz.")]
        public int VeterinerId { get; set; }

        [Range(1, int.MaxValue,
            ErrorMessage = "Geçerli bir hizmet seçiniz.")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Randevu tarihi zorunludur.")]
        public DateTime RandevuTarihi { get; set; }

        [StringLength(500)]
        public string? Aciklama { get; set; }
    }
}
