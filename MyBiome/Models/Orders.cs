using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyBiome.Models
{
        public class Orders
        {

        [System.ComponentModel.DataAnnotations.Key]
        public int Id { get; set; }
        
        public string? UserId { get; set; }

        /// <summary>O que foi cobrado, ja com o desconto tirado.</summary>
        public decimal GrandTotal { get; set; }

        /// <summary>
        /// O codigo usado e quanto valeu, copiados para a encomenda. Ficam
        /// aqui e nao so na tabela dos codigos porque uma campanha pode ser
        /// alterada ou apagada, e a encomenda tem de continuar a explicar o
        /// preco que cobrou.
        /// </summary>
        [StringLength(32)]
        public string? DiscountCode { get; set; }

        public decimal DiscountAmount { get; set; }

        [Required(ErrorMessage = "Please give the country")]
        public string Country { get; set; }

        [Required(ErrorMessage = "Please give the first name")]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Please give the last name")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "Please give the address")]
        public string Adress { get; set; }

        [Required(ErrorMessage = "Please give the county or state")]
        public string State { get; set; }

        // Guardado como numero, por isso o codigo postal portugues entra
        // sem as tres casas finais. O intervalo e largo de proposito: a lista
        // de paises nao e so Portugal.
        [Range(1000, 99999999, ErrorMessage = "Please give a valid postcode")]
        public int PostalCode { get; set; }

        [Required(ErrorMessage = "Please give the email")]
        [EmailAddress(ErrorMessage = "Please give a valid email")]
        public string EmailAddress { get; set; }

        [Required(ErrorMessage = "Please give the phone number")]
        public string Phone { get; set; }

        // Opcional: era obrigatorio sem querer (string nao-nullable com
        // Nullable habilitado) e uma encomenda sem notas era recusada em
        // silencio, com redireccionamento para o carrinho e sem mensagem.
        public string? OrderNotes { get; set; }

        public DateTime? OrderDate { get; set; }

        public string? OrderStatus { get; set; }   

     


	}
}
