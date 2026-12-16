using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using NToastNotify;
using System.Security.Claims;

namespace MyBiome.Controllers
{
    [Authorize]
    public class FavoritesController : Controller
    {
        private readonly DataContext _context;
        private readonly IToastNotification _toastNotification;

        public FavoritesController(DataContext context, IToastNotification toastNotification)
        {
            _context = context;
            _toastNotification = toastNotification;
        }

        private string UtilizadorActual => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        private bool PedeJson => Pedidos.PedeJson(Request);

        public async Task<IActionResult> Favorites()
        {
            string userId = UtilizadorActual;

            // Antes eram tres consultas: os favoritos, depois os ids, depois
            // os produtos outra vez. O Include ja traz o produto.
            List<Products> favoritos = await _context.Favorites
                .AsNoTracking()
                .Where(f => f.CostumerId == userId && f.Products != null)
                .Include(f => f.Products)
                .OrderByDescending(f => f.Id)
                .Select(f => f.Products!)
                .ToListAsync();

            // A vista fica na pasta do Dashboard, que e por onde se chega a
            // ela no menu. A que estava em Views/Favorites era uma maqueta
            // com produtos escritos a mao e nunca mostrou nada de verdade.
            return View("~/Views/Dashboard/Favorites.cshtml", favoritos);
        }

        /// <summary>
        /// Liga e desliga o favorito no mesmo botao.
        ///
        /// A accao antiga aceitava GET, o que punha o browser a gravar na
        /// base ao carregar uma imagem ou ao pre-visitar o link, e nao
        /// verificava se o produto ja la estava: carregar duas vezes deixava
        /// duas linhas iguais na tabela.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int id, string? returnUrl = null)
        {
            string userId = UtilizadorActual;

            bool existe = await _context.Products.AnyAsync(p => p.Id == id);

            if (!existe)
            {
                return Responder(false, 0, "erro", "That product no longer exists.", id, returnUrl);
            }

            List<Favorites> linhas = await _context.Favorites
                .Where(f => f.CostumerId == userId && f.ProductId == id)
                .ToListAsync();

            bool ficouFavorito;
            string mensagem;

            if (linhas.Count > 0)
            {
                // RemoveRange e nao Remove: se ficaram duplicados da versao
                // antiga, saem todos de uma vez.
                _context.Favorites.RemoveRange(linhas);
                ficouFavorito = false;
                mensagem = "Removed from favourites.";
            }
            else
            {
                _context.Favorites.Add(new Favorites { CostumerId = userId, ProductId = id });
                ficouFavorito = true;
                mensagem = "Saved to favourites.";
            }

            await _context.SaveChangesAsync();

            int total = await _context.Favorites.CountAsync(f => f.CostumerId == userId);

            return Responder(ficouFavorito, total, "ok", mensagem, id, returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int id, string? returnUrl = null)
        {
            string userId = UtilizadorActual;

            List<Favorites> linhas = await _context.Favorites
                .Where(f => f.CostumerId == userId && f.ProductId == id)
                .ToListAsync();

            if (linhas.Count > 0)
            {
                _context.Favorites.RemoveRange(linhas);
                await _context.SaveChangesAsync();
            }

            int total = await _context.Favorites.CountAsync(f => f.CostumerId == userId);

            return Responder(false, total, "ok", "Removed from favourites.", id, returnUrl);
        }

        private IActionResult Responder(
            bool favorito, int total, string tipo, string mensagem, int produtoId, string? returnUrl)
        {
            if (PedeJson)
            {
                return Json(new { favorito, total, tipo, mensagem, produtoId });
            }

            if (tipo == "erro")
            {
                _toastNotification.AddErrorToastMessage(mensagem);
            }
            else
            {
                _toastNotification.AddSuccessToastMessage(mensagem);
            }

            // O Referer vinha de fora e era usado tal e qual, o que dava erro
            // sem Referer e redireccionava para fora do site com um de fora.
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Favorites));
        }
    }
}
