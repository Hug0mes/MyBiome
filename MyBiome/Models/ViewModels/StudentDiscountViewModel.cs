using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models.ViewModels
{
    public class StudentDiscountViewModel
    {
        [Required(ErrorMessage = "Please give your school email")]
        [EmailAddress(ErrorMessage = "Please give a valid email")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        /// <summary>Preenchido depois de o codigo ser emitido.</summary>
        public string? Code { get; set; }

        public int Percent { get; set; }

        public DateTime? ValidUntil { get; set; }

        /// <summary>Ja tinha pedido um codigo: este e o mesmo de antes.</summary>
        public bool JaTinha { get; set; }

        /// <summary>O codigo que ja tinha foi gasto ou passou da validade.</summary>
        public bool Gasto { get; set; }

        public bool TemCodigo => !string.IsNullOrEmpty(Code);
    }
}
