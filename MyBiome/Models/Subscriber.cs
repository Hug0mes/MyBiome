using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models
{
    /// <summary>
    /// Quem se inscreveu na lista pelo formulario do rodape.
    ///
    /// A tabela ja existia na base de dados, com gente inscrita, mas nao
    /// havia modelo nenhum no codigo e o formulario do rodape tinha
    /// action="#": as inscricoes nunca chegaram a lado nenhum.
    /// </summary>
    public class Subscriber
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        public DateTime SubscribedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;
    }
}
