using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using MyBiome.Models;

namespace MyBiome.Infrastructure.Conversa
{
    /// <summary>
    /// O assistente da loja. Reconhece um punhado de perguntas e responde-as
    /// com o que esta na base de dados.
    ///
    /// Duas regras que o desenho todo serve:
    ///
    /// 1. O assistente nunca inventa. Cada numero que diz — encomenda, data,
    ///    portes, dias de rega — foi lido da base ou da PoliticaDaLoja. Se
    ///    nao reconhece a pergunta, diz que nao sabe.
    ///
    /// 2. O identificador do cliente vem de quem esta autenticado, nunca do
    ///    texto. Se viesse do texto, bastava escrever o numero de outra
    ///    pessoa para ler as compras dela.
    /// </summary>
    public class Assistente
    {
        private readonly DataContext _context;
        private readonly IStringLocalizer<Textos> _textos;

        public Assistente(DataContext context, IStringLocalizer<Textos> textos)
        {
            _context = context;
            _textos = textos;
        }

        /// <summary>
        /// Os botoes desta resposta. Calculados uma vez no inicio de
        /// <see cref="Responder"/>, que e chamado uma vez por pedido.
        /// </summary>
        private IReadOnlyList<Sugestao> _botoes = Array.Empty<Sugestao>();

        public async Task<Resposta> Responder(string? texto, string? userId)
        {
            _botoes = await Botoes();

            var pergunta = LeitorDePerguntas.Ler(texto);

            // Nao reconheceu nenhuma pergunta feita: ainda pode ser o nome de
            // uma planta do catalogo.
            if (pergunta == Pergunta.NaoPercebi)
            {
                var candidatas = await ProcurarPlantas(texto);

                if (candidatas.Count == 1)
                {
                    return Cuidados(candidatas[0]);
                }

                if (candidatas.Count > 1)
                {
                    return Qual(candidatas);
                }
            }

            return pergunta switch
            {
                Pergunta.Inicio => Inicio(),
                Pergunta.MinhasEncomendas => await Encomendas(userId),
                Pergunta.QuandoRegar => await Regas(userId),
                Pergunta.Portes => Portes(),
                Pergunta.Devolucoes => Devolucoes(),
                Pergunta.DescontoEstudante => DescontoEstudante(),
                Pergunta.PlantasParaAnimais => await ParaAnimais(),
                Pergunta.PlantasFaceis => await Faceis(),
                Pergunta.PlantasDeSombra => await DeSombra(),
                Pergunta.Contacto => Contacto(),
                _ => NaoPercebi()
            };
        }

        // ---------- as respostas ----------

        private Resposta Inicio() => new(
            _textos["I read the shop, I do not guess. Start with one of these."],
            _botoes);

        private async Task<Resposta> Encomendas(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new Resposta(
                    _textos["Your orders are behind your account. Sign in and I will read them to you."],
                    _botoes,
                    "/Identity/Account/Login",
                    _textos["Sign in"]);
            }

            var encomendas = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.Id)
                .Take(3)
                .ToListAsync();

            if (encomendas.Count == 0)
            {
                return new Resposta(
                    _textos["No orders yet. The catalogue is there, and it is in no hurry."],
                    _botoes,
                    "/Products/ListProducts",
                    _textos["See the plants"]);
            }

            var linhas = encomendas.Select(o => _textos[
                "Order #{0}, {1}, {2} \u20ac. Status: {3}.",
                o.Id,
                o.OrderDate.HasValue ? o.OrderDate.Value.ToString("d MMMM") : _textos["no date"].Value,
                o.GrandTotal.ToString("0.00"),
                string.IsNullOrWhiteSpace(o.OrderStatus) ? _textos["pending"].Value : o.OrderStatus].Value);

            string texto = string.Join("\n", linhas)
                + "\n"
                + _textos["Mainland deliveries take {0} to {1} working days once they leave us.",
                    PoliticaDaLoja.DiasUteisContinenteMin,
                    PoliticaDaLoja.DiasUteisContinenteMax].Value;

            return new Resposta(texto, _botoes, "/Order/Index", _textos["All my orders"]);
        }

        private async Task<Resposta> Regas(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new Resposta(
                    _textos["Your garden is behind your account. Sign in and I will tell you what is thirsty."],
                    _botoes,
                    "/Identity/Account/Login",
                    _textos["Sign in"]);
            }

            // As plantas compradas, com a ultima rega registada de cada uma.
            var compras = await (from encomenda in _context.Orders
                                 join item in _context.OrderItems on encomenda.Id equals item.OrderId
                                 where encomenda.UserId == userId
                                 select new { item.ProductId, encomenda.OrderDate })
                                .ToListAsync();

            if (compras.Count == 0)
            {
                return new Resposta(
                    _textos["Nothing to water: no plants bought yet. The easiest garden of all."],
                    _botoes,
                    "/Products/ListProducts",
                    _textos["See the plants"]);
            }

            var ids = compras.Select(c => c.ProductId).Distinct().ToList();

            var produtos = await _context.Products
                .Where(p => ids.Contains(p.Id))
                .ToListAsync();

            var regas = await _context.WateringLogs
                .Where(w => w.UserId == userId && ids.Contains(w.ProductId))
                .GroupBy(w => w.ProductId)
                .Select(g => new { ProductId = g.Key, Ultima = g.Max(w => w.WateredOn) })
                .ToListAsync();

            var estado = produtos
                .Select(p =>
                {
                    DateTime? ultimaRega = regas.FirstOrDefault(r => r.ProductId == p.Id)?.Ultima;
                    DateTime? compradaEm = compras.Where(c => c.ProductId == p.Id).Max(c => c.OrderDate);
                    DateTime partida = (ultimaRega ?? compradaEm ?? DateTime.Today).Date;

                    return new
                    {
                        Planta = p,
                        Dias = (partida.AddDays(p.WateringIntervalDays) - DateTime.Today).Days
                    };
                })
                .OrderBy(e => e.Dias)
                .ToList();

            var comSede = estado.Where(e => e.Dias <= 0).ToList();

            if (comSede.Count == 1)
            {
                return new Resposta(
                    _textos["{0} is asking for water today. The rest can wait.", comSede[0].Planta.Name],
                    _botoes,
                    "/MyGarden/Index",
                    _textos["Open my garden"]);
            }

            if (comSede.Count > 1)
            {
                return new Resposta(
                    _textos["{0} plants are asking for water today: {1}.",
                        comSede.Count,
                        string.Join(", ", comSede.Select(e => e.Planta.Name))],
                    _botoes,
                    "/MyGarden/Index",
                    _textos["Open my garden"]);
            }

            var proxima = estado.First();

            return new Resposta(
                _textos["Nothing today. Next is {0}, in {1} days.", proxima.Planta.Name, proxima.Dias],
                _botoes,
                "/MyGarden/Index",
                _textos["Open my garden"]);
        }

        private Resposta Portes() => new(
            _textos["{0} \u20ac to mainland Portugal, {1} \u20ac to the islands, {2} \u20ac to the rest of Europe. Above {3} \u20ac you pay nothing.",
                PoliticaDaLoja.PortesContinente.ToString("0.00"),
                PoliticaDaLoja.PortesIlhas.ToString("0.00"),
                PoliticaDaLoja.PortesEuropa.ToString("0.00"),
                PoliticaDaLoja.PortesGratisAPartirDe.ToString("0.00")],
            _botoes,
            "/Pages/Shipping",
            _textos["Shipping in full"]);

        private Resposta Devolucoes() => new(
            _textos["{0} days to send it back, no reason needed. If the plant arrived in a bad way, tell us within {1} days: a plant does not wait.",
                PoliticaDaLoja.DiasParaDevolver,
                PoliticaDaLoja.DiasParaReclamarPlantaEstragada],
            _botoes,
            "/Pages/Shipping",
            _textos["Returns in full"]);

        private Resposta DescontoEstudante() => new(
            _textos["{0}% off with a school or university email address. The code lasts {1} days.",
                PoliticaDaLoja.PercentagemEstudante,
                PoliticaDaLoja.DiasDoCodigoDeEstudante],
            _botoes,
            "/Pages/StudentDiscount",
            _textos["Get the code"]);

        private async Task<Resposta> ParaAnimais()
        {
            var plantas = await _context.Products
                .Where(p => p.Status == "Active" && p.PetSafe)
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (plantas.Count == 0)
            {
                return new Resposta(
                    _textos["None marked safe around animals right now. Better to say so than to guess."],
                    _botoes);
            }

            return new Resposta(
                _textos["{0} plants are safe around cats and dogs. {1} are a place to start.",
                    plantas.Count,
                    Tres(plantas)],
                _botoes,
                "/Products/ListProducts?petSafe=true",
                _textos["See them all"]);
        }

        private async Task<Resposta> Faceis()
        {
            var plantas = await _context.Products
                .Where(p => p.Status == "Active" && p.Care == CareLevel.Easy)
                .OrderBy(p => p.WateringIntervalDays)
                .ToListAsync();

            if (plantas.Count == 0)
            {
                return new Resposta(_textos["None marked easy right now."], _botoes);
            }

            return new Resposta(
                _textos["{0} plants forgive a forgetful week. {1}, for instance.",
                    plantas.Count,
                    Tres(plantas)],
                _botoes,
                "/PlantFinder/Index",
                _textos["Answer four questions instead"]);
        }

        private async Task<Resposta> DeSombra()
        {
            var plantas = await _context.Products
                .Where(p => p.Status == "Active" && p.Light == LightNeed.Shade)
                .OrderBy(p => p.Name)
                .ToListAsync();

            if (plantas.Count == 0)
            {
                return new Resposta(
                    _textos["Nothing here lives in deep shade. Indirect light is the next best thing."],
                    _botoes,
                    "/PlantFinder/Index",
                    _textos["Answer four questions instead"]);
            }

            return new Resposta(
                _textos["{0} plants live where the sun does not reach: {1}.",
                    plantas.Count,
                    Tres(plantas)],
                _botoes,
                "/PlantFinder/Index",
                _textos["Answer four questions instead"]);
        }

        /// <summary>
        /// Escreveram uma palavra que serve a mais do que uma planta —
        /// "ficus", que esta em duas. Em vez de escolher por elas ou de
        /// dizer que nao sabe, pergunta qual, e os nomes sao os botoes.
        /// </summary>
        private Resposta Qual(IReadOnlyList<Products> plantas) => new(
            _textos["More than one plant answers to that name. Which of them?"],
            plantas.Select(p => new Sugestao(p.Name, p.Name)).ToList());

        private Resposta Cuidados(Products planta)
        {
            string luz = planta.Light switch
            {
                LightNeed.Shade => _textos["shade"].Value,
                LightNeed.FullSun => _textos["full sun"].Value,
                _ => _textos["indirect light"].Value
            };

            string animais = planta.PetSafe
                ? _textos["Safe around animals."].Value
                : _textos["Keep it away from curious animals."].Value;

            return new Resposta(
                _textos["{0}: {1}, water every {2} days. {3}",
                    planta.Name, luz, planta.WateringIntervalDays, animais],
                _botoes,
                $"/Products/Details/{planta.Id}",
                _textos["Full details"]);
        }

        private Resposta Contacto() => new(
            _textos["Email {0}, phone {1}. {2}.",
                PoliticaDaLoja.Email,
                PoliticaDaLoja.Telefone,
                PoliticaDaLoja.Horario],
            _botoes,
            "/Pages/Contact",
            _textos["Write to us"]);

        private Resposta NaoPercebi() => new(
            _textos["That one I do not know, and I would rather say so than invent it. These I do know."],
            _botoes);

        // ---------- ajudas ----------

        /// <summary>
        /// Procura no texto o nome de uma planta do catalogo.
        ///
        /// Ninguem escreve "Monstera Deliciosa": escreve "monstera". Por isso
        /// nao basta procurar o nome inteiro — ha que aceitar uma palavra
        /// dele. Mas so uma palavra que pertenca a uma planta so: "plant"
        /// aparece em "Snake Plant" e em "Rubber Plant", e quem escreve
        /// "quero uma plant" nao esta a falar de nenhuma das duas. As
        /// palavras repetidas no catalogo ficam de fora sozinhas, sem lista
        /// de excepcoes para manter a mao.
        /// </summary>
        private async Task<IReadOnlyList<Products>> ProcurarPlantas(string? texto)
        {
            var nenhuma = Array.Empty<Products>();

            if (string.IsNullOrWhiteSpace(texto))
            {
                return nenhuma;
            }

            string limpo = LeitorDePerguntas.Normalizar(texto);

            if (limpo.Length < 3)
            {
                return nenhuma;
            }

            var escritas = limpo.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

            var plantas = (await _context.Products
                    .Where(p => p.Status == "Active")
                    .Select(p => new { p.Id, p.Name })
                    .ToListAsync())
                .Select(p => new { p.Id, Limpo = LeitorDePerguntas.Normalizar(p.Name) })
                .Where(p => p.Limpo.Length >= 3)
                .ToList();

            // O nome inteiro dentro do texto e a prova mais forte. Entre
            // "Ficus" e "Ficus Lyrata", ganha o nome mais comprido.
            var porNomeInteiro = plantas
                .Where(p => limpo.Contains(p.Limpo, StringComparison.Ordinal))
                .OrderByDescending(p => p.Limpo.Length)
                .FirstOrDefault();

            if (porNomeInteiro != null)
            {
                return await _context.Products
                    .Where(p => p.Id == porNomeInteiro.Id)
                    .ToListAsync();
            }

            // A quem pertence cada palavra. Uma palavra de uma planta so
            // leva direita a ela; uma de duas ou tres faz-se a pergunta; uma
            // de mais do que isso ("plant") nao diz nada e e ignorada.
            var donos = new Dictionary<string, List<int>>();

            foreach (var planta in plantas)
            {
                foreach (var palavra in planta.Limpo.Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct())
                {
                    if (palavra.Length < 4)
                    {
                        continue;
                    }

                    if (!donos.TryGetValue(palavra, out var lista))
                    {
                        donos[palavra] = lista = new List<int>();
                    }

                    if (!lista.Contains(planta.Id))
                    {
                        lista.Add(planta.Id);
                    }
                }
            }

            // Cinco e onde este catalogo parte ao meio: "ficus" esta em
            // quatro plantas e "cactus" em quatro — perguntar qual delas faz
            // sentido. "plant" esta em sete, e quem escreve "plant" nao esta
            // a nomear nada.
            const int DemasiadoComum = 5;

            var porPalavra = escritas
                .Where(palavra => donos.TryGetValue(palavra, out var donas)
                               && donas.Count <= DemasiadoComum)
                .OrderBy(palavra => donos[palavra].Count)
                .ThenByDescending(palavra => palavra.Length)
                .FirstOrDefault();

            if (porPalavra == null)
            {
                return nenhuma;
            }

            var ids = donos[porPalavra];

            return await _context.Products
                .Where(p => ids.Contains(p.Id))
                .OrderBy(p => p.Name)
                .ToListAsync();
        }

        private string Tres(IEnumerable<Products> plantas) =>
            string.Join(", ", plantas.Take(3).Select(p => p.Name));

        /// <summary>
        /// Os botoes que acompanham todas as respostas. O assistente e de
        /// botoes primeiro: escrever e o caminho de quem quer, nao o unico.
        /// </summary>
        private async Task<IReadOnlyList<Sugestao>> Botoes()
        {
            var lista = new List<Sugestao>
            {
                new(_textos["My orders"], "encomendas"),
                new(_textos["When do I water?"], "regar"),
                new(_textos["Shipping and returns"], "portes")
            };

            // Um filtro de plantas so entra se houver plantas que lhe
            // respondam. Hoje as fichas dos produtos tem os cuidados todos
            // iguais — nenhuma marcada como segura para animais, nenhuma de
            // sombra — e um botao "segura para o meu gato" que responde
            // sempre "nenhuma" parece uma avaria sem o ser. Quando as fichas
            // forem preenchidas, os botoes aparecem sozinhos.
            if (await _context.Products.AnyAsync(p => p.Status == "Active" && p.PetSafe))
            {
                lista.Add(new(_textos["Safe for my cat"], "gatos"));
            }

            if (await _context.Products.AnyAsync(p => p.Status == "Active" && p.Light == LightNeed.Shade))
            {
                lista.Add(new(_textos["A plant for a dark corner"], "pouca luz"));
            }

            if (lista.Count < 5) { lista.Add(new(_textos["Student discount"], "estudante")); }
            if (lista.Count < 5) { lista.Add(new(_textos["Talk to a person"], "contacto")); }

            return lista;
        }
    }
}
