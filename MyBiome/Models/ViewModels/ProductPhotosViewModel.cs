using MyBiome.Models;

namespace MyBiome.Models.ViewModels
{
    /// <summary>Um lugar de imagem: o que la esta agora.</summary>
    public record PhotoSlot(int Numero, string Nome, string? Ficheiro, string? Credito);

    /// <summary>
    /// A pagina de sugestao de fotografias. Serve produtos (tres lugares) e
    /// categorias (um so), por isso fala em "lugares" e nao em Image1/2/3.
    /// </summary>
    public class ProductPhotosViewModel
    {
        public int Id { get; set; }

        /// <summary>Nome do produto ou da categoria, para o cabecalho.</summary>
        public string Titulo { get; set; } = string.Empty;

        /// <summary>Busca escrita a mao, quando o nome nao chegou.</summary>
        public string? Termo { get; set; }

        public string? VoltarPara { get; set; }

        public string? EditarPara { get; set; }

        public string AccaoAplicar { get; set; } = string.Empty;

        public string AccaoProcurar { get; set; } = string.Empty;

        /// <summary>Pasta dentro de wwwroot/images onde as imagens vivem.</summary>
        public string Subpasta { get; set; } = "Products";

        /// <summary>Nome a usar no desenho de recurso.</summary>
        public string NomeParaDesenho { get; set; } = string.Empty;

        public IReadOnlyList<PhotoSlot> Lugares { get; set; } = Array.Empty<PhotoSlot>();

        public IReadOnlyList<PlantPhoto> Photos { get; set; } = Array.Empty<PlantPhoto>();
    }
}
