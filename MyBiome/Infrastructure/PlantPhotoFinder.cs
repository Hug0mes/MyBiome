using Microsoft.Extensions.Caching.Memory;
using MyBiome.Models;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace MyBiome.Infrastructure
{
    /// <summary>
    /// Procura fotografias de uma planta na Wikimedia Commons.
    ///
    /// Porque Commons e nao um gerador de imagens: a fotografia que o cliente
    /// ve e a planta que ele vai receber. Um modelo de imagem devolve uma
    /// planta verosimil que pode nao ser aquela especie, e numa loja isso nao
    /// e um detalhe estetico. Na Commons as fotografias sao reais e estao
    /// arrumadas por especie, por isso o que vem e mesmo a planta certa.
    ///
    /// O caminho e: nome do produto -> artigo da Wikipedia (que resolve nomes
    /// comuns, "Boston fern" da "Nephrolepis exaltata") -> categoria da
    /// Commons com esse nome -> ficheiros dessa categoria. A imagem principal
    /// do artigo vem a frente, porque e a escolhida para representar a especie
    /// e quase sempre a melhor.
    ///
    /// Nada e aceite sozinho: isto devolve candidatos para o Admin escolher.
    /// </summary>
    public class PlantPhotoFinder
    {
        // A Wikimedia pede que cada cliente se identifique. Identifica a
        // aplicacao e mais nada: nao vai daqui nenhum dado de quem usa o site.
        private const string UserAgent = "MyBiome/1.0 (plant shop catalogue tool)";

        /// <summary>Largura com que as fotografias entram no catalogo.</summary>
        private const int LarguraDaLoja = 800;

        private const string Commons = "https://commons.wikimedia.org/w/api.php";
        private const string Wikipedia = "https://en.wikipedia.org/w/api.php";

        private readonly IHttpClientFactory _clientes;
        private readonly IMemoryCache _cache;
        private readonly ILogger<PlantPhotoFinder> _log;

        public PlantPhotoFinder(IHttpClientFactory clientes, IMemoryCache cache, ILogger<PlantPhotoFinder> log)
        {
            _clientes = clientes;
            _cache = cache;
            _log = log;
        }

        /// <summary>
        /// Termos a tentar, do mais preciso para o menos. Os nomes do catalogo
        /// trazem muitas vezes o nome cientifico entre parenteses — "Pothos
        /// (Epipremnum aureum)", "Snake Plant (Sansevieria)" — e e esse que
        /// acerta. Mas nem sempre: em "Ficus Lyrata (Fiddle Leaf Fig)" o que
        /// esta entre parenteses e o nome comum. Por isso tenta-se tudo, e a
        /// Wikipedia resolve o que for redireccionamento.
        /// </summary>
        internal static IEnumerable<string> TermosDeBusca(string nome)
        {
            nome = (nome ?? string.Empty).Trim();

            var bases = new List<string>();

            Match parentese = Regex.Match(nome, @"\(([^)]+)\)");

            if (parentese.Success)
            {
                bases.Add(parentese.Groups[1].Value.Trim());
            }

            string semParenteses = Regex.Replace(nome, @"\s*\([^)]*\)", "").Trim();

            if (semParenteses.Length > 0)
            {
                bases.Add(semParenteses);
            }

            if (nome.Length > 0)
            {
                bases.Add(nome);
            }

            var vistos = new HashSet<string>(StringComparer.Ordinal);

            foreach (string termo in bases)
            {
                foreach (string variante in new[] { termo, FormaBinomial(termo) })
                {
                    if (variante.Length > 0 && vistos.Add(variante))
                    {
                        yield return variante;
                    }
                }
            }
        }

        /// <summary>
        /// "Monstera Deliciosa" -> "Monstera deliciosa".
        ///
        /// A Wikipedia so normaliza a primeira letra do titulo: o resto e
        /// sensivel a maiusculas. Como os nomes cientificos se escrevem com o
        /// genero em maiuscula e a especie em minuscula, um nome de catalogo
        /// escrito com as duas iniciais grandes nao encontra o artigo —
        /// "Monstera Deliciosa" nao existe, "Monstera deliciosa" existe.
        /// </summary>
        internal static string FormaBinomial(string termo)
        {
            string[] palavras = termo.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (palavras.Length is < 2 or > 3)
            {
                return termo;
            }

            var saida = new List<string>(palavras.Length);

            for (int i = 0; i < palavras.Length; i++)
            {
                string palavra = palavras[i];

                saida.Add(i == 0
                    ? char.ToUpperInvariant(palavra[0]) + palavra.Substring(1).ToLowerInvariant()
                    : palavra.ToLowerInvariant());
            }

            return string.Join(' ', saida);
        }

        public async Task<IReadOnlyList<PlantPhoto>> Procurar(string nome, int maximo = 18, CancellationToken ct = default)
        {
            string chave = $"fotos:{nome}:{maximo}";

            if (_cache.TryGetValue(chave, out IReadOnlyList<PlantPhoto>? guardadas) && guardadas != null)
            {
                return guardadas;
            }

            List<PlantPhoto> fotos;

            try
            {
                fotos = await ProcurarMesmo(nome, maximo, ct);
            }
            catch (Exception ex)
            {
                // A Commons responde "too busy" com alguma frequencia. Uma
                // sugestao que falha nao pode deitar abaixo o backoffice.
                _log.LogWarning(ex, "Nao foi possivel procurar fotografias de {Planta}", nome);
                return Array.Empty<PlantPhoto>();
            }

            // Meia hora chega: o catalogo da Commons nao muda de minuto a
            // minuto e isto evita martelar a API em cada F5.
            _cache.Set(chave, (IReadOnlyList<PlantPhoto>)fotos, TimeSpan.FromMinutes(30));

            return fotos;
        }

        private async Task<List<PlantPhoto>> ProcurarMesmo(string nome, int maximo, CancellationToken ct)
        {
            HttpClient cliente = _clientes.CreateClient("wikimedia");

            var titulos = new List<string>();

            foreach (string termo in TermosDeBusca(nome))
            {
                (string? artigo, string? imagemPrincipal) = await ResolverArtigo(cliente, termo, ct);

                if (imagemPrincipal != null)
                {
                    titulos.Add(NomeNormalizado("File:" + imagemPrincipal));
                }

                if (artigo != null)
                {
                    titulos.AddRange(await FicheirosDaCategoria(cliente, artigo, maximo, ct));
                }

                if (titulos.Count > 0)
                {
                    break;
                }
            }

            // Ultimo recurso: pesquisa livre na Commons. Fica para o fim
            // porque devolve muito ruido e porque e a parte da API que mais
            // vezes responde que esta ocupada.
            if (titulos.Count == 0)
            {
                titulos.AddRange(await PesquisaLivre(cliente, TermosDeBusca(nome).FirstOrDefault() ?? nome, maximo, ct));
            }

            List<string> unicos = titulos
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(maximo)
                .ToList();

            if (unicos.Count == 0)
            {
                return new List<PlantPhoto>();
            }

            return await Detalhes(cliente, unicos, ct);
        }

        /// <summary>
        /// Nome -> titulo do artigo (ja com redireccionamentos resolvidos) e
        /// ficheiro da imagem principal.
        /// </summary>
        private async Task<(string? Artigo, string? Imagem)> ResolverArtigo(HttpClient cliente, string termo, CancellationToken ct)
        {
            string url = Wikipedia +
                "?action=query&format=json&redirects=1&prop=pageimages&piprop=name" +
                "&titles=" + WebUtility.UrlEncode(termo);

            using JsonDocument doc = await Ler(cliente, url, ct);

            if (!doc.RootElement.TryGetProperty("query", out JsonElement query) ||
                !query.TryGetProperty("pages", out JsonElement pages))
            {
                return (null, null);
            }

            foreach (JsonProperty pagina in pages.EnumerateObject())
            {
                // Uma pagina que nao existe vem com id negativo.
                if (pagina.Name.StartsWith("-"))
                {
                    continue;
                }

                string? titulo = pagina.Value.TryGetProperty("title", out JsonElement t) ? t.GetString() : null;
                string? imagem = pagina.Value.TryGetProperty("pageimage", out JsonElement i) ? i.GetString() : null;

                return (titulo, imagem);
            }

            return (null, null);
        }

        private async Task<List<string>> FicheirosDaCategoria(HttpClient cliente, string categoria, int maximo, CancellationToken ct)
        {
            // categorymembers nao passa pelo motor de pesquisa, por isso e
            // bastante mais fiavel do que a pesquisa livre.
            string url = Commons +
                "?action=query&format=json&list=categorymembers&cmtype=file" +
                "&cmlimit=" + maximo +
                "&cmtitle=" + WebUtility.UrlEncode("Category:" + categoria);

            using JsonDocument doc = await Ler(cliente, url, ct);

            var titulos = new List<string>();

            if (doc.RootElement.TryGetProperty("query", out JsonElement query) &&
                query.TryGetProperty("categorymembers", out JsonElement membros))
            {
                foreach (JsonElement membro in membros.EnumerateArray())
                {
                    if (membro.TryGetProperty("title", out JsonElement t) && t.GetString() is string titulo)
                    {
                        titulos.Add(titulo);
                    }
                }
            }

            return titulos;
        }

        private async Task<List<string>> PesquisaLivre(HttpClient cliente, string termo, int maximo, CancellationToken ct)
        {
            string url = Commons +
                "?action=query&format=json&list=search&srnamespace=6" +
                "&srlimit=" + maximo +
                "&srsearch=" + WebUtility.UrlEncode(termo);

            using JsonDocument doc = await Ler(cliente, url, ct);

            var titulos = new List<string>();

            if (doc.RootElement.TryGetProperty("query", out JsonElement query) &&
                query.TryGetProperty("search", out JsonElement resultados))
            {
                foreach (JsonElement resultado in resultados.EnumerateArray())
                {
                    if (resultado.TryGetProperty("title", out JsonElement t) && t.GetString() is string titulo)
                    {
                        titulos.Add(titulo);
                    }
                }
            }

            return titulos;
        }

        /// <summary>
        /// Um unico pedido para os detalhes de todos os ficheiros: endereco,
        /// miniatura, autor e licenca.
        /// </summary>
        private async Task<List<PlantPhoto>> Detalhes(HttpClient cliente, List<string> titulos, CancellationToken ct)
        {
            string url = Commons +
                "?action=query&format=json&prop=imageinfo&iiprop=url|extmetadata|mime" +
                "&iiurlwidth=320" +
                "&titles=" + WebUtility.UrlEncode(string.Join("|", titulos));

            using JsonDocument doc = await Ler(cliente, url, ct);

            // A API devolve os titulos com espacos onde foram pedidos com
            // underscores ("File:Monstera_deliciosa2.jpg" volta como
            // "File:Monstera deliciosa2.jpg"). Sem normalizar as duas pontas,
            // a imagem principal do artigo — a melhor da lista — era pedida e
            // depois deitada fora por nao casar com nada.
            var porTitulo = new Dictionary<string, PlantPhoto>(StringComparer.OrdinalIgnoreCase);

            if (doc.RootElement.TryGetProperty("query", out JsonElement query) &&
                query.TryGetProperty("pages", out JsonElement pages))
            {
                foreach (JsonProperty pagina in pages.EnumerateObject())
                {
                    PlantPhoto? foto = Converter(pagina.Value);

                    if (foto != null)
                    {
                        porTitulo[NomeNormalizado(foto.Title)] = foto;
                    }
                }
            }

            // Pela ordem com que foram pedidos: a imagem principal do artigo
            // vem primeiro e deve continuar a vir.
            return titulos
                .Select(NomeNormalizado)
                .Where(porTitulo.ContainsKey)
                .Select(t => porTitulo[t])
                .ToList();
        }

        private static string NomeNormalizado(string titulo) => titulo.Replace('_', ' ').Trim();

        private static PlantPhoto? Converter(JsonElement pagina)
        {
            if (!pagina.TryGetProperty("title", out JsonElement tituloEl) ||
                !pagina.TryGetProperty("imageinfo", out JsonElement info) ||
                info.GetArrayLength() == 0)
            {
                return null;
            }

            JsonElement primeiro = info[0];

            string? mime = Texto(primeiro, "mime");

            // SVG, PDF, video e som aparecem nas categorias e nao servem de
            // fotografia de produto.
            if (mime != "image/jpeg" && mime != "image/png" && mime != "image/webp")
            {
                return null;
            }

            var extra = primeiro.TryGetProperty("extmetadata", out JsonElement em) ? em : default;

            return new PlantPhoto
            {
                Title = tituloEl.GetString() ?? string.Empty,
                ThumbUrl = Texto(primeiro, "thumburl") ?? Texto(primeiro, "url") ?? string.Empty,
                PageUrl = Texto(primeiro, "descriptionurl") ?? string.Empty,
                Author = SemMarcacao(TextoExtra(extra, "Artist")),
                License = SemMarcacao(TextoExtra(extra, "LicenseShortName"))
            };
        }

        private static string? Texto(JsonElement elemento, string nome) =>
            elemento.TryGetProperty(nome, out JsonElement v) ? v.GetString() : null;

        private static string? TextoExtra(JsonElement extra, string nome)
        {
            if (extra.ValueKind != JsonValueKind.Object ||
                !extra.TryGetProperty(nome, out JsonElement campo) ||
                !campo.TryGetProperty("value", out JsonElement valor))
            {
                return null;
            }

            return valor.ValueKind == JsonValueKind.String ? valor.GetString() : null;
        }

        /// <summary>
        /// O campo do autor vem em HTML, muitas vezes com um link. Guardar
        /// HTML de fora para o mostrar depois numa pagina seria abrir a porta
        /// a marcacao que nao controlamos.
        /// </summary>
        internal static string SemMarcacao(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return string.Empty;
            }

            string semEtiquetas = Regex.Replace(html, "<[^>]+>", " ");
            string semEspacos = Regex.Replace(WebUtility.HtmlDecode(semEtiquetas), @"\s+", " ").Trim();

            return semEspacos.Length > 160 ? semEspacos.Substring(0, 160) : semEspacos;
        }

        private static async Task<JsonDocument> Ler(HttpClient cliente, string url, CancellationToken ct)
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Get, url);
            pedido.Headers.Add("User-Agent", UserAgent);

            using HttpResponseMessage resposta = await cliente.SendAsync(pedido, ct);
            resposta.EnsureSuccessStatusCode();

            await using Stream corpo = await resposta.Content.ReadAsStreamAsync(ct);

            return await JsonDocument.ParseAsync(corpo, cancellationToken: ct);
        }

        /// <summary>
        /// Descarrega a fotografia escolhida, no tamanho que a loja usa.
        ///
        /// Recebe o titulo do ficheiro, nao um endereco: o endereco e pedido
        /// a API, o que resolve dois problemas de uma vez. Primeiro, a
        /// Commons so serve as miniaturas que ja existem — inventar uma
        /// largura no endereco (.../800px-nome.jpg) devolve 400, e e a API
        /// que manda gerar o tamanho pedido. Segundo, o formulario do
        /// backoffice deixa de poder apontar o servidor a um endereco
        /// qualquer.
        /// </summary>
        public async Task<(byte[] Bytes, string Extensao)?> Descarregar(string titulo, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(titulo) || !titulo.StartsWith("File:", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            HttpClient cliente = _clientes.CreateClient("wikimedia");

            string pedidoUrl = Commons +
                "?action=query&format=json&prop=imageinfo&iiprop=url|mime" +
                "&iiurlwidth=" + LarguraDaLoja +
                "&titles=" + WebUtility.UrlEncode(titulo);

            string? url;
            string? mime;

            using (JsonDocument doc = await Ler(cliente, pedidoUrl, ct))
            {
                if (!doc.RootElement.TryGetProperty("query", out JsonElement query) ||
                    !query.TryGetProperty("pages", out JsonElement pages))
                {
                    return null;
                }

                JsonElement? info = pages.EnumerateObject()
                    .Select(pg => pg.Value)
                    .Where(v => v.TryGetProperty("imageinfo", out JsonElement ii) && ii.GetArrayLength() > 0)
                    .Select(v => (JsonElement?)v.GetProperty("imageinfo")[0])
                    .FirstOrDefault();

                if (info == null)
                {
                    return null;
                }

                url = Texto(info.Value, "thumburl") ?? Texto(info.Value, "url");
                mime = Texto(info.Value, "mime");
            }

            string? extensao = mime switch
            {
                "image/jpeg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                _ => null
            };

            if (url == null || extensao == null)
            {
                return null;
            }

            // Mesmo vindo da API, confirma-se que o endereco e da Wikimedia.
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
                uri.Scheme != Uri.UriSchemeHttps ||
                !uri.Host.EndsWith("wikimedia.org", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            using var pedido = new HttpRequestMessage(HttpMethod.Get, uri);
            pedido.Headers.Add("User-Agent", UserAgent);

            using HttpResponseMessage resposta = await cliente.SendAsync(pedido, ct);

            if (!resposta.IsSuccessStatusCode)
            {
                return null;
            }

            byte[] bytes = await resposta.Content.ReadAsByteArrayAsync(ct);

            // 12 MB de tecto, para um ficheiro enorme nao encher o disco.
            return bytes.Length is > 0 and < 12 * 1024 * 1024 ? (bytes, extensao) : null;
        }

    }
}
