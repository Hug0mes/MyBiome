using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;
using System.Security.Claims;

namespace MyBiome.Controllers
{
    /// <summary>
    /// O Meu Jardim: as plantas que o cliente comprou, a ficha de cuidados de
    /// cada uma e o calendario de rega.
    /// </summary>
    [Authorize]
    public class MyGardenController : Controller
    {
        private readonly DataContext _context;
        private readonly IStringLocalizer<Textos> _textos;
        private readonly IToastNotification _toastNotification;

        public MyGardenController(DataContext context, IToastNotification toastNotification, IStringLocalizer<Textos> textos)
        {
            _textos = textos;
            _context = context;
            _toastNotification = toastNotification;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var comprados = await ComprasDoCliente(userId);

            if (!comprados.Any())
            {
                return View(new MyGardenViewModel());
            }

            var productIds = comprados.Select(c => c.ProductId).ToList();

            var produtos = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            // Ultima rega registada por planta.
            var regas = await _context.WateringLogs
                .Where(w => w.UserId == userId && productIds.Contains(w.ProductId))
                .GroupBy(w => w.ProductId)
                .Select(g => new { ProductId = g.Key, Ultima = g.Max(w => w.WateredOn) })
                .ToListAsync();

            var model = new MyGardenViewModel
            {
                Plants = comprados
                    .Select(c =>
                    {
                        var produto = produtos.FirstOrDefault(p => p.Id == c.ProductId);
                        if (produto == null)
                        {
                            return null;
                        }

                        return new GardenPlant
                        {
                            Product = produto,
                            Quantity = c.Quantity,
                            BoughtOn = c.BoughtOn,
                            LastWatered = regas.FirstOrDefault(r => r.ProductId == c.ProductId)?.Ultima
                        };
                    })
                    .Where(p => p != null)
                    .Select(p => p!)
                    .OrderBy(p => p.NextWatering)
                    .ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Water(int productId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // So se pode registar rega de uma planta que foi mesmo comprada:
            // sem isto, qualquer id de produto servia.
            var comprados = await ComprasDoCliente(userId);

            if (!comprados.Any(c => c.ProductId == productId))
            {
                return NotFound();
            }

            _context.WateringLogs.Add(new WateringLog
            {
                UserId = userId!,
                ProductId = productId,
                WateredOn = DateTime.UtcNow.Date
            });

            await _context.SaveChangesAsync();

            _toastNotification.AddSuccessToastMessage(_textos["Watering recorded"]);

            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Plantas que este cliente comprou, com a quantidade total e a data da
        /// encomenda mais recente de cada uma.
        /// </summary>
        private async Task<List<CompraResumo>> ComprasDoCliente(string? userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return new List<CompraResumo>();
            }

            var linhas = await (from encomenda in _context.Orders
                                join item in _context.OrderItems on encomenda.Id equals item.OrderId
                                where encomenda.UserId == userId
                                select new { item.ProductId, item.Quantity, encomenda.OrderDate })
                               .ToListAsync();

            return linhas
                .GroupBy(l => l.ProductId)
                .Select(g => new CompraResumo
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(l => l.Quantity),
                    BoughtOn = g.Max(l => l.OrderDate)
                })
                .ToList();
        }

        private class CompraResumo
        {
            public int ProductId { get; set; }
            public int Quantity { get; set; }
            public DateTime? BoughtOn { get; set; }
        }
    }
}
