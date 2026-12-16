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
        private const string Subpasta = "Products";

        private readonly DataContext _context;
        private readonly PlantPhotoFinder _fotos;
        private readonly PhotoLibrary _biblioteca;
        private readonly IToastNotification _toast;

        public ProductPhotosController(
            DataContext context,
            PlantPhotoFinder fotos,
            PhotoLibrary biblioteca,
            IToastNotification toast)
        {
            _context = context;
            _fotos = fotos;
            _biblioteca = biblioteca;
            _toast = toast;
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

        /// <param name="termo">
        /// Busca escrita a mao. O nome do produto acerta quase sempre, mas
        /// quando nao acerta era preciso mudar o nome do produto para
        /// experimentar outra coisa.
        /// </param>
        public async Task<IActionResult> Suggest(int id, string? termo, CancellationToken ct)
        {
            Products? produto = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id, ct);

            if (produto == null)
            {
                return NotFound();
            }

            string procura = string.IsNullOrWhiteSpace(termo) ? produto.Name : termo.Trim();

            IReadOnlyList<PlantPhoto> sugestoes = await _fotos.Procurar(procura, ct: ct);

            if (sugestoes.Count == 0)
            {
                _toast.AddWarningToastMessage($"Nao encontramos fotografias para \"{procura}\".");
            }

            return View(new ProductPhotosViewModel
            {
                Titulo = produto.Name,
                Termo = termo,
                VoltarPara = Url.Action("Index", "Products"),
                EditarPara = Url.Action("Edit", "Products", new { id = produto.Id }),
                AccaoAplicar = Url.Action(nameof(Apply)) ?? "/ProductPhotos/Apply",
                AccaoProcurar = Url.Action(nameof(Suggest), new { id }) ?? "/ProductPhotos/Suggest",
                Id = produto.Id,
                Subpasta = Subpasta,
                NomeParaDesenho = produto.Name,
                Lugares = new[]
                {
                    new PhotoSlot(1, "Principal", produto.Image1, produto.Image1Credit),
                    new PhotoSlot(2, "Detalhe 1", produto.Image2, produto.Image2Credit),
                    new PhotoSlot(3, "Detalhe 2", produto.Image3, produto.Image3Credit)
                },
                Photos = sugestoes
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int id, int slot, string title, string credit, string? termo, CancellationToken ct)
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

            string? ficheiro = await _biblioteca.GuardarDaCommons(title, Subpasta, ct);

            if (ficheiro == null)
            {
                _toast.AddErrorToastMessage("Nao foi possivel descarregar essa fotografia.");
                return RedirectToAction(nameof(Suggest), new { id, termo });
            }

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

            await ApagarAnterior(anterior, ct);

            _toast.AddSuccessToastMessage($"Imagem {slot} de {produto.Name} actualizada.");

            return RedirectToAction(nameof(Suggest), new { id, termo });
        }

        /// <summary>
        /// Apaga a fotografia que estava no lugar, mas so depois de a nova
        /// estar gravada na base: se apagasse antes e a gravacao falhasse, o
        /// produto ficava sem nenhuma. E so se mais ninguem a usar.
        /// </summary>
        private async Task ApagarAnterior(string? ficheiro, CancellationToken ct)
        {
            if (!PhotoLibrary.NomeDeCarregamento(ficheiro))
            {
                return;
            }

            bool emUso = await _context.Products.AnyAsync(p =>
                p.Image1 == ficheiro || p.Image2 == ficheiro || p.Image3 == ficheiro, ct);

            if (!emUso)
            {
                _biblioteca.Apagar(ficheiro!, Subpasta);
            }
        }
    }
}
