using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;

namespace MyBiome.Controllers
{
    /// <summary>
    /// Sugestao de fotografias para um produto, a partir da Wikimedia Commons.
    ///
    /// O automatismo poupa a procura; a decisao continua a ser de uma pessoa.
    /// Nenhuma fotografia entra no catalogo sem o Admin carregar no botao, e
    /// quando entra e descarregada para o servidor em vez de ficar um link
    /// para o site de outra pessoa, que pode mudar ou desaparecer.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class ProductPhotosController : Controller
    {
        private readonly DataContext _context;
        private readonly PlantPhotoFinder _fotos;
        private readonly IWebHostEnvironment _ambiente;
        private readonly IToastNotification _toast;
        private readonly string _pastaImagens;

        public ProductPhotosController(
            DataContext context,
            PlantPhotoFinder fotos,
            IWebHostEnvironment ambiente,
            IToastNotification toast)
        {
            _context = context;
            _fotos = fotos;
            _ambiente = ambiente;
            _toast = toast;
            _pastaImagens = Path.Combine(_ambiente.WebRootPath, "images", "Products");
        }

        /// <summary>
        /// O desenho de recurso para uma planta sem fotografia. Aberto a toda
        /// a gente porque aparece na loja, e nao toca na base de dados.
        /// </summary>
        [AllowAnonymous]
        [ResponseCache(Duration = 86400, Location = ResponseCacheLocation.Any)]
        public IActionResult Placeholder(string? nome)
        {
            return Content(PlantPlaceholder.Svg(nome), "image/svg+xml");
        }

        public async Task<IActionResult> Suggest(int id, CancellationToken ct)
        {
            Products? produto = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, ct);

            if (produto == null)
            {
                return NotFound();
            }

            IReadOnlyList<PlantPhoto> sugestoes = await _fotos.Procurar(produto.Name, ct: ct);

            if (sugestoes.Count == 0)
            {
                _toast.AddWarningToastMessage(
                    $"Nao encontramos fotografias para \"{produto.Name}\". " +
                    "Tenta por o nome cientifico entre parenteses no nome do produto.");
            }

            return View(new ProductPhotosViewModel
            {
                Product = produto,
                Photos = sugestoes
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int id, int slot, string title, string credit, CancellationToken ct)
        {
            if (slot is < 1 or > 3)
            {
                return BadRequest();
            }

            Products? produto = await _context.Products.FirstOrDefaultAsync(p => p.Id == id, ct);

            if (produto == null)
            {
                return NotFound();
            }

            var descarga = await _fotos.Descarregar(title, ct);

            if (descarga == null)
            {
                _toast.AddErrorToastMessage("Nao foi possivel descarregar essa fotografia.");
                return RedirectToAction(nameof(Suggest), new { id });
            }

            Directory.CreateDirectory(_pastaImagens);

            string ficheiro = $"{Guid.NewGuid()}_commons{descarga.Value.Extensao}";

            await System.IO.File.WriteAllBytesAsync(
                Path.Combine(_pastaImagens, ficheiro), descarga.Value.Bytes, ct);

            string? anterior = slot switch
            {
                1 => produto.Image1,
                2 => produto.Image2,
                _ => produto.Image3
            };

            switch (slot)
            {
                case 1:
                    produto.Image1 = ficheiro;
                    produto.Image1Credit = credit;
                    break;
                case 2:
                    produto.Image2 = ficheiro;
                    produto.Image2Credit = credit;
                    break;
                default:
                    produto.Image3 = ficheiro;
                    produto.Image3Credit = credit;
                    break;
            }

            await _context.SaveChangesAsync(ct);

            await ApagarAnterior(anterior, produto.Id, ct);

            _toast.AddSuccessToastMessage($"Imagem {slot} de {produto.Name} actualizada.");

            return RedirectToAction(nameof(Suggest), new { id });
        }

        /// <summary>
        /// Apaga a fotografia que estava no lugar, mas so depois de a nova
        /// estar gravada na base: se apagasse antes e a gravacao falhasse, o
        /// produto ficava sem nenhuma.
        ///
        /// Duas condicoes antes de apagar. A primeira: o ficheiro tem de ter
        /// nome de carregamento, um GUID seguido de underscore. As imagens
        /// que vieram com o projecto — "1_plant.png", "repeat.png" — sao
        /// partilhadas por varios produtos, e apagar uma delas deixa todos os
        /// outros sem imagem. A segunda: mais nenhum produto pode estar a
        /// usar aquele ficheiro.
        /// </summary>
        private async Task ApagarAnterior(string? ficheiro, int idDoProduto, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(ficheiro) || !NomeDeCarregamento(ficheiro))
            {
                return;
            }

            bool usadoPorOutro = await _context.Products.AnyAsync(p =>
                p.Id != idDoProduto &&
                (p.Image1 == ficheiro || p.Image2 == ficheiro || p.Image3 == ficheiro), ct);

            // O proprio produto tambem pode ter a mesma imagem noutro lugar.
            bool usadoAqui = await _context.Products.AnyAsync(p =>
                p.Id == idDoProduto &&
                (p.Image1 == ficheiro || p.Image2 == ficheiro || p.Image3 == ficheiro), ct);

            if (usadoPorOutro || usadoAqui)
            {
                return;
            }

            try
            {
                string caminho = Path.Combine(_pastaImagens, Path.GetFileName(ficheiro));

                if (System.IO.File.Exists(caminho))
                {
                    System.IO.File.Delete(caminho);
                }
            }
            catch (IOException)
            {
                // Um ficheiro que nao se consegue apagar nao e razao para
                // estragar uma actualizacao que ja esta feita.
            }
        }

        /// <summary>
        /// "c3af8b4e-1b93-4cbd-a563-fdd70ba18222_commons.jpg" sim,
        /// "1_plant.png" nao.
        /// </summary>
        private static bool NomeDeCarregamento(string ficheiro)
        {
            int underscore = ficheiro.IndexOf('_');

            return underscore == 36 && Guid.TryParse(ficheiro.Substring(0, 36), out _);
        }

    }
}
