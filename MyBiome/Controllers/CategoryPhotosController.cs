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
    /// O mesmo que o ProductPhotos, mas para a imagem de tema de uma
    /// categoria. Usa a mesma vista, porque a diferenca e so haver um lugar
    /// em vez de tres.
    ///
    /// Aqui a busca pelo nome acerta menos: "Indoor Plants" ou "Pots &amp;
    /// Accessories" nao sao especies. Dai a caixa de busca da pagina — para a
    /// categoria "Succulents &amp; Cacti" escreve-se "Echeveria" e ja ha por
    /// onde escolher.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class CategoryPhotosController : Controller
    {
        private const string Subpasta = "categories";

        private readonly DataContext _context;
        private readonly PlantPhotoFinder _fotos;
        private readonly PhotoLibrary _biblioteca;
        private readonly IToastNotification _toast;

        public CategoryPhotosController(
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

        public async Task<IActionResult> Suggest(int id, string? termo, CancellationToken ct)
        {
            Category? categoria = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id, ct);

            if (categoria == null)
            {
                return NotFound();
            }

            string procura = string.IsNullOrWhiteSpace(termo) ? categoria.Name : termo.Trim();

            IReadOnlyList<PlantPhoto> sugestoes = await _fotos.Procurar(procura, ct: ct);

            if (sugestoes.Count == 0)
            {
                _toast.AddWarningToastMessage(
                    $"Nao encontramos fotografias para \"{procura}\". " +
                    "Experimenta o nome de uma planta desta categoria.");
            }

            return View("~/Views/ProductPhotos/Suggest.cshtml", new ProductPhotosViewModel
            {
                Id = categoria.Id,
                Titulo = categoria.Name,
                Termo = termo,
                VoltarPara = Url.Action("Index", "Category"),
                EditarPara = Url.Action("Edit", "Category", new { id = categoria.Id }),
                AccaoAplicar = Url.Action(nameof(Apply)) ?? "/CategoryPhotos/Apply",
                AccaoProcurar = Url.Action(nameof(Suggest), new { id }) ?? "/CategoryPhotos/Suggest",
                Subpasta = Subpasta,
                NomeParaDesenho = categoria.Name,
                Lugares = new[] { new PhotoSlot(1, "Imagem da categoria", categoria.Image, categoria.ImageCredit) },
                Photos = sugestoes
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(int id, string title, string credit, string? termo, CancellationToken ct)
        {
            Category? categoria = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);

            if (categoria == null)
            {
                return NotFound();
            }

            string? ficheiro = await _biblioteca.GuardarDaCommons(title, Subpasta, ct);

            if (ficheiro == null)
            {
                _toast.AddErrorToastMessage("Nao foi possivel descarregar essa fotografia.");
                return RedirectToAction(nameof(Suggest), new { id, termo });
            }

            string? anterior = categoria.Image;

            categoria.Image = ficheiro;
            categoria.ImageCredit = credit;

            await _context.SaveChangesAsync(ct);

            if (PhotoLibrary.NomeDeCarregamento(anterior) &&
                !await _context.Categories.AnyAsync(c => c.Image == anterior, ct))
            {
                _biblioteca.Apagar(anterior!, Subpasta);
            }

            _toast.AddSuccessToastMessage($"Imagem de {categoria.Name} actualizada.");

            return RedirectToAction(nameof(Suggest), new { id, termo });
        }
    }
}
