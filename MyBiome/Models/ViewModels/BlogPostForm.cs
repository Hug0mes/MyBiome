using System.ComponentModel.DataAnnotations;
using MyBiome.Models;

namespace MyBiome.Models.ViewModels
{
    /// <summary>
    /// O formulario de escrita. Nao e o BlogPost directamente para que
    /// ninguem possa mandar no pedido campos que nao lhe pertencem — o autor,
    /// a data ou o id de outra publicacao.
    /// </summary>
    public class BlogPostForm
    {
        public int Id { get; set; }

        public PostTemplate Template { get; set; } = PostTemplate.Nota;

        [Required(ErrorMessage = "A publicacao precisa de um titulo")]
        [StringLength(160, ErrorMessage = "O titulo nao pode passar de 160 caracteres")]
        public string Title { get; set; } = string.Empty;

        [StringLength(400, ErrorMessage = "O resumo nao pode passar de 400 caracteres")]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "Escreve alguma coisa")]
        public string Body { get; set; } = string.Empty;

        [Url(ErrorMessage = "O link tem de ser um endereco completo, a comecar por https://")]
        public string? LinkUrl { get; set; }

        [StringLength(80)]
        public string? LinkText { get; set; }

        public bool Published { get; set; } = true;

        public IFormFile? Cover { get; set; }

        /// <summary>Se ficar marcado, a capa actual sai e nao entra outra.</summary>
        public bool RemoverCapa { get; set; }

        public List<IFormFile>? Fotos { get; set; }

        public List<string>? Legendas { get; set; }

        /// <summary>Ids das fotografias da galeria a apagar.</summary>
        public List<int>? ApagarFotos { get; set; }

        // --- so para desenhar o formulario ---

        public string? CoverActual { get; set; }

        public List<BlogImage> FotosActuais { get; set; } = new();

        public string? AutorActual { get; set; }

        public bool PodeApagar { get; set; }
    }
}
