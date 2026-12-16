using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models
{
    public enum DiscountKind
    {
        /// <summary>Campanha aberta a toda a gente.</summary>
        General = 1,

        /// <summary>Emitido para um estudante, so para ele.</summary>
        Student = 2
    }

    /// <summary>
    /// Um codigo de desconto. Vale uma percentagem do subtotal do carrinho.
    ///
    /// Percentagem e nao valor fixo para nao haver codigos que valem mais do
    /// que a encomenda, e inteiro para nao se andar a arredondar cent
    /// nenhum.
    /// </summary>
    public class DiscountCode
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(32)]
        public string Code { get; set; } = string.Empty;

        [Range(1, 90, ErrorMessage = "The discount must be between 1% and 90%")]
        public int Percent { get; set; }

        [StringLength(160)]
        public string? Description { get; set; }

        public DiscountKind Kind { get; set; } = DiscountKind.General;

        /// <summary>
        /// A quem foi emitido, nos codigos de estudante. Guardado para o
        /// mesmo email nao conseguir pedir um codigo novo de cada vez.
        /// </summary>
        [StringLength(256)]
        public string? IssuedToEmail { get; set; }

        public DateTime ValidFrom { get; set; } = DateTime.UtcNow;

        public DateTime? ValidUntil { get; set; }

        /// <summary>Zero ou menos: sem limite.</summary>
        public int MaxUses { get; set; }

        public int TimesUsed { get; set; }

        public bool Active { get; set; } = true;

        /// <summary>
        /// Uma so pergunta, para a resposta ser a mesma no carrinho e no
        /// momento de fechar a encomenda. Entre as duas coisas pode passar
        /// uma hora, e o codigo pode entretanto esgotar-se ou expirar.
        /// </summary>
        public bool PodeSerUsado(DateTime agora)
        {
            if (!Active) return false;
            if (ValidFrom > agora) return false;
            if (ValidUntil.HasValue && ValidUntil.Value < agora) return false;
            if (MaxUses > 0 && TimesUsed >= MaxUses) return false;

            return true;
        }
    }
}
