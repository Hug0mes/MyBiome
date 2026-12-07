using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyBiome.Models
{
    /// <summary>
    /// Registo de uma rega feita por um cliente a uma planta que comprou.
    /// A proxima rega e calculada a partir da mais recente.
    /// </summary>
    public class WateringLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [ForeignKey("AppUser")]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey("Products")]
        public int ProductId { get; set; }

        public DateTime WateredOn { get; set; }

        public AppUser? AppUser { get; set; }

        public Products? Products { get; set; }
    }
}
