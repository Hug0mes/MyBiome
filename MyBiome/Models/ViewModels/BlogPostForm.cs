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

        public PostTemplate Template { get; set; } = PostTemplate.Note;

        [Required(ErrorMessage = "The post needs a title")]
        [StringLength(160, ErrorMessage = "The title cannot be longer than 160 characters")]
        public string Title { get; set; } = string.Empty;

        [StringLength(400, ErrorMessage = "The summary cannot be longer than 400 characters")]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "Write something")]
        public string Body { get; set; } = string.Empty;

        [Url(ErrorMessage = "The link must be a full address, starting with https://")]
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
