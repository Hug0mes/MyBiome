using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models
{
    /// <summary>
    /// Uma mensagem deixada na pagina de contacto.
    ///
    /// Fica gravada em vez de ser enviada por email: o site ainda nao tem
    /// servidor de email configurado, e uma mensagem na base de dados e
    /// melhor do que uma mensagem que se perde. Ve-se no backoffice.
    /// </summary>
    public class ContactMessage
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Please give your name")]
        [StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please give your email")]
        [EmailAddress(ErrorMessage = "Please give a valid email")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please choose a subject")]
        [StringLength(120)]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please write your message")]
        [StringLength(4000, ErrorMessage = "The message cannot be longer than 4000 characters")]
        public string Body { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        /// <summary>Marcada como tratada no backoffice.</summary>
        public bool Handled { get; set; }
    }
}
