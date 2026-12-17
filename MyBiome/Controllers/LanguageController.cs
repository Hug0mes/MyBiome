using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace MyBiome.Controllers
{
    /// <summary>Trocar a lingua do site.</summary>
    public class LanguageController : Controller
    {
        private static readonly string[] Aceites = { "en-GB", "pt-PT" };

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Set(string? culture, string? returnUrl)
        {
            // So as duas que o site tem. Sem isto, qualquer coisa escrita no
            // formulario ia parar ao cookie.
            if (string.IsNullOrEmpty(culture) || !Aceites.Contains(culture))
            {
                return Voltar(returnUrl);
            }

            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    HttpOnly = false
                });

            return Voltar(returnUrl);
        }

        /// <summary>
        /// Volta a pagina onde a pessoa estava. O Url.IsLocalUrl e o que
        /// impede que um endereco de fora venha pendurado no returnUrl.
        /// </summary>
        private IActionResult Voltar(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
