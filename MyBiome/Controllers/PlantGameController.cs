using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;

namespace MyBiome.Controllers
{
    /// <summary>
    /// Jogo da palavra do dia. A resposta nunca vai para o cliente enquanto o
    /// jogo nao termina: o browser envia a tentativa e recebe so as cores.
    /// </summary>
    [AllowAnonymous]
    public class PlantGameController : Controller
    {
        private const string SessionKey = "PlantGame";

        private readonly DataContext _context;

        public PlantGameController(DataContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var jogo = await CarregarJogoDoDia();

            ViewBag.WordLength = jogo.Answer.Length;
            ViewBag.MaxAttempts = PlantWordGame.MaxAttempts;
            ViewBag.PuzzleNumber = PlantWordGame.PuzzleNumber(DateTime.Today);

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> State()
        {
            var jogo = await CarregarJogoDoDia();
            return Json(await Resumo(jogo));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Guess([FromForm] string word)
        {
            var jogo = await CarregarJogoDoDia();
            var estado = LerEstado(jogo.Answer.Length);

            if (Terminado(estado, jogo.Answer))
            {
                return Json(await Resumo(jogo));
            }

            string tentativa = PlantWordGame.OnlyLetters(word ?? string.Empty);

            if (tentativa.Length != jogo.Answer.Length)
            {
                return Json(new { error = $"A palavra tem {jogo.Answer.Length} letras." });
            }

            estado.Guesses.Add(tentativa);
            GuardarEstado(estado);

            return Json(await Resumo(jogo));
        }

        // ----- apoio -----

        private async Task<JogoDoDia> CarregarJogoDoDia()
        {
            // So contam produtos de categorias de plantas: um vaso de
            // terracota nao da uma boa palavra do dia.
            var produtos = await _context.Products
                .Include(p => p.SubCategory)
                .ThenInclude(s => s!.Category)
                .Where(p => p.Status == "Active")
                .ToListAsync();

            var plantas = produtos
                .Where(p => !PlantWordGame.IsNonPlantCategory(p.SubCategory?.Category?.Name)
                            && !PlantWordGame.IsNonPlantCategory(p.SubCategory?.Name))
                .ToList();

            var pool = PlantWordGame.ExtractWords(plantas);
            string resposta = PlantWordGame.WordOfTheDay(pool, DateTime.Today);

            // Produto a que a palavra pertence, para poder ser mostrado no fim.
            var produto = plantas.FirstOrDefault(p =>
                PlantWordGame.OnlyLetters(p.Name).Contains(resposta, StringComparison.Ordinal));

            return new JogoDoDia { Answer = resposta, Product = produto };
        }

        private EstadoJogo LerEstado(int wordLength)
        {
            var estado = HttpContext.Session.GetJson<EstadoJogo>(SessionKey);
            string hoje = DateTime.Today.ToString("yyyy-MM-dd");

            // Dia novo, ou o tamanho da palavra mudou porque o catalogo mudou:
            // em qualquer dos casos o tabuleiro anterior deixa de servir.
            if (estado == null || estado.Day != hoje || estado.WordLength != wordLength)
            {
                estado = new EstadoJogo { Day = hoje, WordLength = wordLength };
            }

            return estado;
        }

        private void GuardarEstado(EstadoJogo estado)
        {
            HttpContext.Session.SetJson(SessionKey, estado);
        }

        private static bool Terminado(EstadoJogo estado, string resposta)
        {
            return estado.Guesses.Count >= PlantWordGame.MaxAttempts
                   || estado.Guesses.Any(g => g == resposta);
        }

        private Task<object> Resumo(JogoDoDia jogo)
        {
            var estado = LerEstado(jogo.Answer.Length);

            bool acertou = estado.Guesses.Any(g => g == jogo.Answer);
            bool terminado = Terminado(estado, jogo.Answer);

            object resultado = new
            {
                puzzle = PlantWordGame.PuzzleNumber(DateTime.Today),
                length = jogo.Answer.Length,
                maxAttempts = PlantWordGame.MaxAttempts,
                guesses = estado.Guesses
                    .Select(g => new
                    {
                        word = g,
                        marks = PlantWordGame.Mark(g, jogo.Answer).Select(m => (int)m).ToArray()
                    })
                    .ToArray(),
                solved = acertou,
                finished = terminado,

                // A resposta e o produto so saem daqui depois do jogo acabar.
                answer = terminado ? jogo.Answer : null,
                productId = terminado ? jogo.Product?.Id : null,
                productName = terminado ? jogo.Product?.Name : null,
                productImage = terminado ? jogo.Product?.Image1 : null
            };

            return Task.FromResult(resultado);
        }

        private class JogoDoDia
        {
            public string Answer { get; set; } = string.Empty;
            public Products? Product { get; set; }
        }

        public class EstadoJogo
        {
            public string Day { get; set; } = string.Empty;
            public int WordLength { get; set; }
            public List<string> Guesses { get; set; } = new List<string>();
        }
    }
}
