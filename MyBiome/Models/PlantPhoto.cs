namespace MyBiome.Models
{
    /// <summary>
    /// Uma fotografia sugerida para um produto, ainda por aceitar. So existe
    /// em memoria enquanto o Admin decide; nada disto vai para a base de
    /// dados sem alguem carregar no botao.
    /// </summary>
    public class PlantPhoto
    {
        /// <summary>Titulo do ficheiro no Commons, por exemplo "File:Monstera.jpg".</summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>Miniatura, para a grelha de escolha.</summary>
        public string ThumbUrl { get; set; } = string.Empty;

        /// <summary>Pagina do ficheiro no Commons, para onde a atribuicao aponta.</summary>
        public string PageUrl { get; set; } = string.Empty;

        public string Author { get; set; } = string.Empty;

        public string License { get; set; } = string.Empty;

        /// <summary>
        /// A linha de credito a guardar com o produto. As licencas Creative
        /// Commons obrigam a dizer quem tirou a fotografia e sob que licenca,
        /// por isso isto nao e um extra: e a condicao para poder usar a foto.
        /// </summary>
        public string Credit =>
            string.Join(" · ", new[]
            {
                // Nem todos os ficheiros tem autor preenchido. Deixar a linha
                // so com a licenca daria a entender que nao ha autor a
                // creditar; dizer que nao esta indicado e honesto, e o link
                // para a pagina do ficheiro e o que a propria Commons
                // recomenda nesse caso.
                string.IsNullOrWhiteSpace(Author) ? "Autor nao indicado" : Author,
                string.IsNullOrWhiteSpace(License) ? null : License,
                string.IsNullOrWhiteSpace(PageUrl) ? null : PageUrl
            }.Where(p => p != null));
    }
}
