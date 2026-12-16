using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;

namespace MyBiome.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly DataContext _context;
        private readonly IToastNotification _toast;

        public AdminController(DataContext context, IToastNotification toast)
        {
            _context = context;
            _toast = toast;
        }

        /// <summary>
        /// O painel. As contagens eram numeros escritos a mao no HTML
        /// ("Products 2,919", "Costumers 5,381") e os links nao iam a lado
        /// nenhum. Agora sao contagens a serio e levam as paginas que ja
        /// existiam.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            return View(new AdminDashboardViewModel
            {
                Produtos = await _context.Products.CountAsync(),
                ProdutosActivos = await _context.Products.CountAsync(p => p.Status == "Active"),
                SemStock = await _context.Products.CountAsync(p => p.Stock <= 0),
                Categorias = await _context.Categories.CountAsync(),
                Encomendas = await _context.Orders.CountAsync(),
                EncomendasPendentes = await _context.Orders.CountAsync(o => o.OrderStatus == "pending"),
                Publicacoes = await _context.BlogPosts.CountAsync(),
                Inscritos = await _context.Subscribers.CountAsync(s => s.IsActive),
                MensagensPorLer = await _context.ContactMessages.CountAsync(m => !m.Handled),
                CodigosActivos = await _context.DiscountCodes.CountAsync(d => d.Active)
            });
        }

        /// <summary>
        /// As mensagens do formulario de contacto e quem esta na lista.
        ///
        /// O formulario de contacto gravava-as e ninguem as conseguia ler:
        /// sem esta pagina era um formulario que engolia mensagens.
        /// </summary>
        public async Task<IActionResult> Messages()
        {
            return View(new AdminMessagesViewModel
            {
                Mensagens = await _context.ContactMessages
                    .AsNoTracking()
                    .OrderByDescending(m => m.SentAt)
                    .Take(200)
                    .ToListAsync(),

                Inscritos = await _context.Subscribers
                    .AsNoTracking()
                    .OrderByDescending(s => s.SubscribedAt)
                    .Take(200)
                    .ToListAsync(),

                Codigos = await _context.DiscountCodes
                    .AsNoTracking()
                    .OrderByDescending(d => d.ValidFrom)
                    .Take(200)
                    .ToListAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkHandled(int id)
        {
            ContactMessage? mensagem = await _context.ContactMessages.FindAsync(id);

            if (mensagem == null)
            {
                _toast.AddErrorToastMessage("That message no longer exists.");
                return RedirectToAction(nameof(Messages));
            }

            mensagem.Handled = !mensagem.Handled;
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Messages));
        }
    }
}
