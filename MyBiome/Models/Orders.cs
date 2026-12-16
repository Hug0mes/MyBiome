using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyBiome.Models
{
        public class Orders
        {

        [System.ComponentModel.DataAnnotations.Key]
        public int Id { get; set; }
        
        public string? UserId { get; set; }

        public decimal GrandTotal { get; set; }

        [Required(ErrorMessage = "Indique o pais")]
        public string Country { get; set; }

        [Required(ErrorMessage = "Indique o primeiro nome")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Indique o apelido")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Indique a morada")]
        public string Adress { get; set; }

        [Required(ErrorMessage = "Indique o distrito")]
        public string State { get; set; }

        // Guardado como numero, por isso o codigo postal portugues entra
        // sem as tres casas finais. O intervalo e largo de proposito: a lista
        // de paises nao e so Portugal.
        [Range(1000, 99999999, ErrorMessage = "Indique um codigo postal valido")]
        public int PostalCode { get; set; }

        [Required(ErrorMessage = "Indique o email")]
        [EmailAddress(ErrorMessage = "Indique um email valido")]
        public string EmailAddress { get; set; }

        [Required(ErrorMessage = "Indique o telefone")]
        public string Phone { get; set; }

        // Opcional: era obrigatorio sem querer (string nao-nullable com
        // Nullable habilitado) e uma encomenda sem notas era recusada em
        // silencio, com redireccionamento para o carrinho e sem mensagem.
        public string? OrderNotes { get; set; }

        public DateTime? OrderDate { get; set; }

        public string? OrderStatus { get; set; }   

     


	}
}
