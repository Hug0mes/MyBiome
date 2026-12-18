using Microsoft.AspNetCore.Mvc;
using MyBiome.Infrastructure.Conversa;
using System.Security.Claims;

namespace MyBiome.Controllers
{
    /// <summary>
    /// A janela de conversa do site. So responde; nao muda nada.
    /// </summary>
    public class AssistantController : Controller
    {
        /// <summary>
        /// Um texto mais comprido do que isto nao e uma pergunta: e alguem a
        /// despejar coisas na caixa. Corta-se antes de chegar a base.
        /// </summary>
        private const int MaximoDeLetras = 200;

        private readonly Assistente _assistente;

        public AssistantController(Assistente assistente)
        {
            _assistente = assistente;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask(string? texto)
        {
            if (texto != null && texto.Length > MaximoDeLetras)
            {
                texto = texto.Substring(0, MaximoDeLetras);
            }

            // Quem fala e quem esta autenticado, e mais ninguem. O
            // identificador nunca vem do texto: se viesse, bastava escrever o
            // numero de outra pessoa para lhe ler as encomendas.
            string? userId = User.Identity?.IsAuthenticated == true
                ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                : null;

            var resposta = await _assistente.Responder(texto, userId);

            return Json(new
            {
                texto = resposta.Texto,
                ligacao = resposta.Ligacao,
                textoDaLigacao = resposta.TextoDaLigacao,
                sugestoes = resposta.Sugestoes.Select(s => new { texto = s.Texto, envio = s.Envio })
            });
        }
    }
}
