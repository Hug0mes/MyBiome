using Microsoft.AspNetCore.Mvc;
using MyBiome.Models;
using MyBiome.Models.ViewModels;

namespace MyBiome.Infrastructure.Components
{
    /// <summary>
    /// O icone do carrinho no cabecalho, com o numero de artigos la dentro.
    ///
    /// Este componente ja existia, mas sem vista e sem ninguem o invocar: a
    /// contagem no cabecalho estava comentada no layout, por isso quem metia
    /// uma planta no carrinho nao via sinal nenhum de que ela la estava.
    /// Devolvia tambem um modelo nulo quando o carrinho estava vazio, o que
    /// rebentaria na vista.
    /// </summary>
    public class SmallCartViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            List<CartItem> carrinho =
                HttpContext.Session.GetJson<List<CartItem>>("Cart") ?? new List<CartItem>();

            return View(new SmallCartViewModel
            {
                NumberOfItems = carrinho.Sum(x => x.Quantity),
                TotalAmount = carrinho.Sum(x => x.Total)
            });
        }
    }
}
