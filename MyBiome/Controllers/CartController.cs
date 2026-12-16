using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;
using System.Globalization;
using System.Security.Claims;

namespace MyBiome.Controllers
{
    public class CartController : Controller
    {
        private const string ChaveCarrinho = "Cart";

        private readonly DataContext _context;
        private readonly IToastNotification _toastNotification;

        public CartController(DataContext context, IToastNotification toastNotification)
        {
            _context = context;
            _toastNotification = toastNotification;
        }

        // ------------------------------------------------------------------
        // Leitura e gravacao do carrinho em sessao
        // ------------------------------------------------------------------

        private List<CartItem> LerCarrinho() =>
            HttpContext.Session.GetJson<List<CartItem>>(ChaveCarrinho) ?? new List<CartItem>();

        private void GravarCarrinho(List<CartItem> carrinho)
        {
            if (carrinho.Count == 0)
            {
                HttpContext.Session.Remove(ChaveCarrinho);
            }
            else
            {
                HttpContext.Session.SetJson(ChaveCarrinho, carrinho);
            }
        }

        /// <summary>
        /// Poe o carrinho de acordo com a base de dados antes de o mostrar ou
        /// de o transformar em encomenda. As linhas ficam em sessao durante
        /// dias, e entretanto o preco muda no backoffice, o stock baixa ou o
        /// produto e desactivado. Sem isto o cliente via precos antigos e
        /// podia encomendar o que ja nao existe.
        /// </summary>
        private async Task<List<CartItem>> SincronizarCarrinho(List<CartItem> carrinho, bool avisar = true)
        {
            if (carrinho.Count == 0)
            {
                return carrinho;
            }

            List<int> ids = carrinho.Select(c => c.ProductId).ToList();

            Dictionary<int, Products> produtos = await _context.Products
                .Where(p => ids.Contains(p.Id) && p.Status == "Active")
                .ToDictionaryAsync(p => p.Id);

            var actualizado = new List<CartItem>();
            bool removeu = false;
            bool reduziu = false;

            foreach (CartItem linha in carrinho)
            {
                if (!produtos.TryGetValue(linha.ProductId, out Products? produto) || produto.Stock <= 0)
                {
                    removeu = true;
                    continue;
                }

                linha.Actualizar(produto);

                if (linha.Quantity > produto.Stock)
                {
                    linha.Quantity = produto.Stock;
                    reduziu = true;
                }

                if (linha.Quantity < 1)
                {
                    linha.Quantity = 1;
                }

                actualizado.Add(linha);
            }

            if (removeu || reduziu)
            {
                GravarCarrinho(actualizado);

                if (avisar && removeu)
                {
                    _toastNotification.AddWarningToastMessage(
                        "We removed products from your cart that are no longer available.");
                }

                if (avisar && reduziu)
                {
                    _toastNotification.AddWarningToastMessage(
                        "We adjusted quantities to the stock available.");
                }
            }

            return actualizado;
        }

        /// <summary>
        /// Para onde voltar depois de mexer no carrinho. Antes usava-se o
        /// cabecalho Referer tal e qual: sem Referer rebentava, e com um
        /// Referer de fora redireccionava para fora do site.
        /// </summary>
        private IActionResult VoltarPara(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------------------
        // Carrinho
        // ------------------------------------------------------------------

        /// <summary>
        /// Os botoes da loja e do carrinho mandam o pedido por fetch e
        /// esperam JSON de volta, para a pagina nao recarregar. Sem
        /// JavaScript o mesmo formulario chega aqui na mesma e leva
        /// redireccionamento, como sempre levou. As regras sao as mesmas nos
        /// dois casos; so muda a resposta.
        /// </summary>
        private bool PedeJson => Pedidos.PedeJson(Request);

        private static string Moeda(decimal valor) =>
            valor.ToString("0.00", CultureInfo.InvariantCulture) + " \u20AC";

        /// <param name="produtoId">
        /// A linha que mexeu, para a pagina saber qual actualizar. Null
        /// quando a resposta e sobre o carrinho todo.
        /// </param>
        private IActionResult Responder(
            List<CartItem> carrinho,
            string? returnUrl,
            string tipo,
            string? mensagem,
            int? produtoId = null)
        {
            if (!PedeJson)
            {
                if (mensagem != null)
                {
                    switch (tipo)
                    {
                        case "erro": _toastNotification.AddErrorToastMessage(mensagem); break;
                        case "aviso": _toastNotification.AddWarningToastMessage(mensagem); break;
                        default: _toastNotification.AddSuccessToastMessage(mensagem); break;
                    }
                }

                return VoltarPara(returnUrl);
            }

            CartItem? linha = produtoId == null
                ? null
                : carrinho.FirstOrDefault(c => c.ProductId == produtoId);

            return Json(new
            {
                tipo,
                mensagem,
                contagem = carrinho.Sum(c => c.Quantity),
                total = Moeda(carrinho.Sum(c => c.Total)),
                vazio = carrinho.Count == 0,
                produtoId,
                removida = produtoId != null && linha == null,
                quantidade = linha?.Quantity ?? 0,
                stock = linha?.Stock ?? 0,
                linhaTotal = linha == null ? null : Moeda(linha.Total)
            });
        }

        public async Task<IActionResult> Index()
        {
            List<CartItem> carrinho = await SincronizarCarrinho(LerCarrinho());

            return View(new CartViewModel
            {
                CartItems = carrinho,
                GrandTotal = carrinho.Sum(x => x.Total)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int id, string? returnUrl = null)
        {
            List<CartItem> carrinho = LerCarrinho();

            Products? produto = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.Status == "Active");

            // Sem esta verificacao, um id inexistente dava erro 500.
            if (produto == null)
            {
                return Responder(carrinho, returnUrl, "erro", "That product is no longer for sale.");
            }

            if (produto.Stock <= 0)
            {
                return Responder(carrinho, returnUrl, "aviso", $"{produto.Name} is out of stock.");
            }

            CartItem? linha = carrinho.FirstOrDefault(c => c.ProductId == id);
            string mensagem;
            string tipo = "ok";

            if (linha == null)
            {
                carrinho.Add(new CartItem(produto));
                mensagem = $"{produto.Name} added to the cart.";
            }
            else if (linha.Quantity >= produto.Stock)
            {
                // O limite de stock existia so no JavaScript da pagina do
                // carrinho, que mostrava um alerta e adicionava na mesma.
                linha.Actualizar(produto);
                tipo = "aviso";
                mensagem = $"We only have {produto.Stock} of {produto.Name}.";
            }
            else
            {
                linha.Actualizar(produto);
                linha.Quantity += 1;
                mensagem = $"{produto.Name}: {linha.Quantity} in the cart.";
            }

            GravarCarrinho(carrinho);

            return Responder(carrinho, returnUrl, tipo, mensagem, id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Decrease(int id)
        {
            List<CartItem> carrinho = LerCarrinho();
            CartItem? linha = carrinho.FirstOrDefault(c => c.ProductId == id);

            // Antes, um carrinho vazio ou um id que nao esta la dava erro 500.
            if (linha == null)
            {
                return Responder(carrinho, null, "aviso", null, id);
            }

            string? mensagem = null;

            if (linha.Quantity > 1)
            {
                linha.Quantity -= 1;
            }
            else
            {
                carrinho.Remove(linha);
                mensagem = $"{linha.ProductName} removed from the cart.";
            }

            GravarCarrinho(carrinho);

            return Responder(carrinho, null, "ok", mensagem, id);
        }

        /// <summary>
        /// Escreve a quantidade directamente. A caixa de numero da pagina do
        /// carrinho nao tinha name nenhum e o botao Update Cart estava fora
        /// do formulario, por isso nao faziam nada.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetQuantity(int id, int quantity)
        {
            List<CartItem> carrinho = LerCarrinho();
            CartItem? linha = carrinho.FirstOrDefault(c => c.ProductId == id);

            if (linha == null)
            {
                return Responder(carrinho, null, "aviso", null, id);
            }

            if (quantity < 1)
            {
                carrinho.Remove(linha);
                GravarCarrinho(carrinho);
                return Responder(carrinho, null, "ok", $"{linha.ProductName} removed from the cart.", id);
            }

            Products? produto = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.Status == "Active");

            if (produto == null)
            {
                carrinho.Remove(linha);
                GravarCarrinho(carrinho);
                return Responder(carrinho, null, "erro", "That product is no longer for sale.", id);
            }

            linha.Actualizar(produto);
            linha.Quantity = Math.Min(quantity, produto.Stock);

            GravarCarrinho(carrinho);

            if (quantity > produto.Stock)
            {
                return Responder(carrinho, null, "aviso",
                    $"We only have {produto.Stock} of {produto.Name}.", id);
            }

            return Responder(carrinho, null, "ok", null, id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            List<CartItem> carrinho = LerCarrinho();
            CartItem? linha = carrinho.FirstOrDefault(c => c.ProductId == id);

            if (linha == null)
            {
                return Responder(carrinho, null, "aviso", null, id);
            }

            carrinho.Remove(linha);
            GravarCarrinho(carrinho);

            return Responder(carrinho, null, "ok", $"{linha.ProductName} removed from the cart.", id);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(ChaveCarrinho);

            return Responder(new List<CartItem>(), null, "ok", "Cart emptied.");
        }

        // ------------------------------------------------------------------
        // Encomenda
        // ------------------------------------------------------------------

        [Authorize]
        public async Task<IActionResult> Checkout()
        {
            List<CartItem> carrinho = await SincronizarCarrinho(LerCarrinho());

            // Dava para chegar ao checkout com o carrinho vazio e gravar uma
            // encomenda de zero euros sem uma unica linha.
            if (carrinho.Count == 0)
            {
                _toastNotification.AddWarningToastMessage("Your cart is empty.");
                return RedirectToAction(nameof(Index));
            }

            return View(new CheckoutViewModel
            {
                CartItems = carrinho,
                Orders = new Orders(),
                GrandTotal = carrinho.Sum(x => x.Total)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CreateOrder(Orders orders)
        {
            List<CartItem> carrinho = await SincronizarCarrinho(LerCarrinho());

            if (carrinho.Count == 0)
            {
                _toastNotification.AddWarningToastMessage("Your cart is empty.");
                return RedirectToAction(nameof(Index));
            }

            // Antes, um formulario invalido redireccionava para o carrinho sem
            // dizer nada e sem guardar o que ja estava escrito. Basta faltar as
            // notas da encomenda, que eram obrigatorias por engano.
            if (!ModelState.IsValid)
            {
                return View(nameof(Checkout), new CheckoutViewModel
                {
                    CartItems = carrinho,
                    Orders = orders,
                    GrandTotal = carrinho.Sum(x => x.Total)
                });
            }

            orders.UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            orders.OrderStatus = "pending";
            orders.OrderDate = DateTime.Now;
            orders.GrandTotal = carrinho.Sum(x => x.Total);

            using var transaccao = await _context.Database.BeginTransactionAsync();

            _context.Orders.Add(orders);
            await _context.SaveChangesAsync();

            foreach (CartItem linha in carrinho)
            {
                _context.OrderItems.Add(new OrderItems
                {
                    OrderId = orders.Id,
                    ProductId = linha.ProductId,
                    Quantity = linha.Quantity,
                    Price = linha.Price
                });

                // O stock nunca descia: encomendava-se a mesma planta sem fim.
                Products? produto = await _context.Products.FindAsync(linha.ProductId);

                if (produto != null)
                {
                    produto.Stock = Math.Max(0, produto.Stock - linha.Quantity);
                }
            }

            await _context.SaveChangesAsync();
            await transaccao.CommitAsync();

            // O carrinho ficava cheio depois de encomendar, e a encomenda
            // seguinte repetia tudo.
            HttpContext.Session.Remove(ChaveCarrinho);

            return RedirectToAction(nameof(Thankyou), new { id = orders.Id });
        }

        [Authorize]
        public IActionResult Thankyou(int? id)
        {
            ViewBag.OrderId = id;

            return View();
        }
    }
}
