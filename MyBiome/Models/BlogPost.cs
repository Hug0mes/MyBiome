using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models
{
    /// <summary>
    /// Os tres modelos de publicacao. O modelo escolhe o que a pagina pede ao
    /// autor e como a publicacao aparece no blog.
    /// </summary>
    public enum PostTemplate
    {
        /// <summary>Texto curto, sem imagem. Para um aviso ou uma novidade.</summary>
        Nota = 1,

        /// <summary>Imagem de capa, resumo e texto longo. Para um artigo.</summary>
        Artigo = 2,

        /// <summary>Varias fotografias com legenda. Para mostrar plantas.</summary>
        Galeria = 3
    }

    public class BlogPost
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "A publicacao precisa de um titulo")]
        [StringLength(160, ErrorMessage = "O titulo nao pode passar de 160 caracteres")]
        public string Title { get; set; } = string.Empty;

        public PostTemplate Template { get; set; } = PostTemplate.Nota;

        /// <summary>Uma linha de abertura. So no Artigo.</summary>
        [StringLength(400)]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "Escreve alguma coisa")]
        public string Body { get; set; } = string.Empty;

        /// <summary>Imagem de capa. So no Artigo.</summary>
        public string? CoverImage { get; set; }

        public string? LinkUrl { get; set; }

        [StringLength(80)]
        public string? LinkText { get; set; }

        public string AuthorId { get; set; } = string.Empty;

        /// <summary>
        /// Guardado na publicacao e nao lido do utilizador de cada vez: se a
        /// conta for apagada, a publicacao continua a saber quem a escreveu.
        /// </summary>
        public string AuthorName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? PublishedAt { get; set; }

        /// <summary>Um rascunho so e visto por quem escreve no blog.</summary>
        public bool Published { get; set; }

        public List<BlogImage>? Images { get; set; }
    }

    /// <summary>Uma fotografia de uma galeria.</summary>
    public class BlogImage
    {
        [Key]
        public int Id { get; set; }

        public int BlogPostId { get; set; }

        public string FileName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? Caption { get; set; }

        public int Ordem { get; set; }

        public BlogPost? BlogPost { get; set; }
    }
}
