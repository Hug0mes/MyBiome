using System.Text;

namespace MyBiome.Infrastructure
{
    /// <summary>
    /// Desenha uma imagem de recurso a partir do nome da planta.
    ///
    /// Nao tenta parecer uma fotografia: e um desenho, e le-se como tal. Uma
    /// fotografia inventada de uma planta que o cliente vai receber em casa
    /// seria uma promessa que a loja nao pode cumprir. Isto resolve outra
    /// coisa, bem mais pequena: o ImageHelper apontava para um no-image.png
    /// que nunca existiu em wwwroot, por isso um produto sem fotografia
    /// mostrava o icone de imagem partida do browser.
    ///
    /// A mesma planta da sempre o mesmo desenho, porque a cor sai de um hash
    /// do nome. Nao ha pedidos a rede nem ficheiros a gravar.
    /// </summary>
    public static class PlantPlaceholder
    {
        /// <summary>
        /// Hash estavel (FNV-1a). O GetHashCode do .NET muda a cada arranque
        /// do processo, o que daria uma cor diferente por cada reinicio.
        /// </summary>
        private static uint Hash(string texto)
        {
            uint h = 2166136261;

            foreach (char c in texto.ToUpperInvariant())
            {
                h ^= c;
                h *= 16777619;
            }

            return h;
        }

        /// <summary>
        /// Ate duas iniciais: "Monstera Deliciosa" da "MD", "Alecrim" da "A".
        /// O que vem entre parenteses nao conta, para "Pothos (Epipremnum
        /// aureum)" nao dar "PE".
        /// </summary>
        private static string Iniciais(string nome)
        {
            int parentese = nome.IndexOf('(');
            string limpo = parentese > 0 ? nome.Substring(0, parentese) : nome;

            string[] palavras = limpo.Split(new[] { ' ', '-', '_' }, StringSplitOptions.RemoveEmptyEntries);

            // So contam as palavras com inicial maiuscula, para
            // "Espada-de-Sao-Jorge" dar "ES" e nao "ED".
            var candidatas = palavras.Where(p => char.IsUpper(p[0])).ToList();

            if (candidatas.Count == 0)
            {
                candidatas = palavras.Where(p => char.IsLetter(p[0])).ToList();
            }

            var iniciais = new StringBuilder();

            foreach (string palavra in candidatas.Take(2))
            {
                iniciais.Append(char.ToUpperInvariant(palavra[0]));
            }

            return iniciais.Length > 0 ? iniciais.ToString() : "?";
        }

        /// <summary>
        /// O SVG completo. Verdes de proposito, e sempre do lado calmo da
        /// roda das cores: o catalogo e de plantas e a grelha tem de parecer
        /// uma grelha, nao um mostruario de cores.
        /// </summary>
        public static string Svg(string? nome, int tamanho = 400)
        {
            nome = string.IsNullOrWhiteSpace(nome) ? "Planta" : nome.Trim();

            uint h = Hash(nome);

            // Verde-amarelado a verde-azulado.
            int matiz = 80 + (int)(h % 90);
            int saturacao = 18 + (int)((h >> 8) % 14);
            int luzFundo = 88 + (int)((h >> 16) % 7);
            int luzFolha = 32 + (int)((h >> 20) % 16);

            string fundo = $"hsl({matiz},{saturacao}%,{luzFundo}%)";
            string folha = $"hsl({matiz},{saturacao + 16}%,{luzFolha}%)";
            string folhaClara = $"hsl({matiz},{saturacao + 10}%,{luzFolha + 14}%)";

            // Pequenas variacoes no desenho, para duas plantas vizinhas na
            // grelha nao sairem iguais.
            int inclinacao = -14 + (int)((h >> 4) % 28);
            int altura = 96 + (int)((h >> 12) % 40);

            string iniciais = System.Net.WebUtility.HtmlEncode(Iniciais(nome));
            string titulo = System.Net.WebUtility.HtmlEncode(nome);

            return $@"<svg xmlns=""http://www.w3.org/2000/svg"" viewBox=""0 0 400 400"" width=""{tamanho}"" height=""{tamanho}"" role=""img"" aria-label=""{titulo}"">
  <title>{titulo}</title>
  <rect width=""400"" height=""400"" fill=""{fundo}""/>
  <g transform=""translate(200 250) rotate({inclinacao})"" fill=""{folha}"" opacity="".85"">
    <ellipse cx=""0"" cy=""-{altura}"" rx=""34"" ry=""{altura}""/>
    <ellipse cx=""-54"" cy=""-{altura - 26}"" rx=""26"" ry=""{altura - 34}"" transform=""rotate(-26 -54 -{altura - 26})"" fill=""{folhaClara}""/>
    <ellipse cx=""54"" cy=""-{altura - 26}"" rx=""26"" ry=""{altura - 34}"" transform=""rotate(26 54 -{altura - 26})"" fill=""{folhaClara}""/>
  </g>
  <path d=""M150 250 h100 l-14 86 a10 10 0 0 1 -10 8 h-52 a10 10 0 0 1 -10 -8 z"" fill=""{folha}"" opacity="".55""/>
  <text x=""200"" y=""196"" text-anchor=""middle"" font-family=""Georgia, serif"" font-size=""64"" fill=""#fff"" opacity="".9"">{iniciais}</text>
</svg>";
        }
    }
}
