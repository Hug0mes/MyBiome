using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace MyBiome.Controllers
{
    /// <summary>
    /// As paginas do rodape. Eram onze links com href="#".
    ///
    /// Sao menos paginas do que links de proposito: Press, Careers e Team
    /// vivem dentro do About como seccoes, e o rodape aponta para a ancora.
    /// Tres paginas quase vazias davam pior impressao do que uma boa.
    /// </summary>
    public class PagesController : Controller
    {
        private readonly DataContext _context;
        private readonly IStringLocalizer<Textos> _textos;
        private readonly IToastNotification _toast;

        public PagesController(DataContext context, IToastNotification toast, IStringLocalizer<Textos> textos)
        {
            _textos = textos;
            _context = context;
            _toast = toast;
        }

        public IActionResult About() => View();

        public IActionResult Shipping() => View();

        public IActionResult Faq() => View();

        public IActionResult GiftCards() => View();

        // ------------------------------------------------------------------
        // Contacto
        // ------------------------------------------------------------------

        public IActionResult Contact() => View(new ContactMessage());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Contact(ContactMessage mensagem)
        {
            if (!ModelState.IsValid)
            {
                return View(mensagem);
            }

            // Estes tres nao vem do formulario, venha o que vier nele.
            mensagem.Id = 0;
            mensagem.SentAt = DateTime.UtcNow;
            mensagem.Handled = false;

            _context.ContactMessages.Add(mensagem);
            await _context.SaveChangesAsync();

            _toast.AddSuccessToastMessage(_textos["Thank you. We will get back to you."]);

            return RedirectToAction(nameof(Contact));
        }

        // ------------------------------------------------------------------
        // Desconto de estudante
        // ------------------------------------------------------------------

        /// <summary>
        /// Dominios que contam como academicos.
        ///
        /// E uma lista e nao uma regra porque nao ha regra: .edu e americano,
        /// .ac.uk e britanico, e em Portugal cada instituicao tem o seu .pt
        /// sem nada que o distinga de uma loja. Acrescentam-se aqui conforme
        /// aparecerem.
        /// </summary>
        private static readonly string[] DominiosAcademicos =
        {
            ".edu", ".ac.uk", ".edu.au", ".edu.br", ".ac.jp",
            "uc.pt", "up.pt", "ulisboa.pt", "ul.pt", "uminho.pt", "ua.pt",
            "uevora.pt", "ualg.pt", "uma.pt", "utad.pt", "ubi.pt",
            "iscte-iul.pt", "novasbe.pt", "unl.pt", "ucp.pt",
            "ipleiria.pt", "ipb.pt", "ipc.pt", "ipp.pt", "ipt.pt", "ipvc.pt",
            "ipsantarem.pt", "ipsetubal.pt", "estg.pt", "isep.ipp.pt"
        };

        public IActionResult StudentDiscount() => View(new StudentDiscountViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StudentDiscount(StudentDiscountViewModel formulario)
        {
            if (!ModelState.IsValid)
            {
                return View(formulario);
            }

            string email = formulario.Email.Trim().ToLowerInvariant();

            if (!EhAcademico(email))
            {
                ModelState.AddModelError(nameof(formulario.Email),
                    "That does not look like a school or university address. " +
                    "Write to us and we will sort it out by hand.");

                return View(formulario);
            }

            // Um email, um codigo. Sem isto bastava carregar no botao outra
            // vez para ter outro desconto.
            DiscountCode? jaEmitido = await _context.DiscountCodes
                .FirstOrDefaultAsync(d => d.IssuedToEmail == email && d.Kind == DiscountKind.Student);

            if (jaEmitido != null)
            {
                formulario.Code = jaEmitido.Code;
                formulario.Percent = jaEmitido.Percent;
                formulario.ValidUntil = jaEmitido.ValidUntil;
                formulario.JaTinha = true;
                formulario.Gasto = !jaEmitido.PodeSerUsado(DateTime.UtcNow);

                return View(formulario);
            }

            var novo = new DiscountCode
            {
                Code = GerarCodigo(),
                Percent = 15,
                Description = "Student discount",
                Kind = DiscountKind.Student,
                IssuedToEmail = email,
                ValidFrom = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddDays(90),
                MaxUses = 1,
                Active = true
            };

            _context.DiscountCodes.Add(novo);
            await _context.SaveChangesAsync();

            formulario.Code = novo.Code;
            formulario.Percent = novo.Percent;
            formulario.ValidUntil = novo.ValidUntil;

            return View(formulario);
        }

        private static bool EhAcademico(string email)
        {
            int arroba = email.LastIndexOf('@');

            if (arroba < 1 || arroba == email.Length - 1)
            {
                return false;
            }

            string dominio = email[(arroba + 1)..];

            return DominiosAcademicos.Any(d =>
                dominio.Equals(d.TrimStart('.'), StringComparison.OrdinalIgnoreCase) ||
                dominio.EndsWith(d.StartsWith('.') ? d : "." + d, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// STU mais seis caracteres. Sem vogais nem caracteres que se
        /// confundam ao ler em voz alta ou a copiar: 0, O, 1, I, L.
        /// </summary>
        private static string GerarCodigo()
        {
            const string alfabeto = "ACDEFGHJKMNPQRTUVWXY2345679";
            char[] letras = new char[6];

            for (int i = 0; i < letras.Length; i++)
            {
                letras[i] = alfabeto[RandomNumberGenerator.GetInt32(alfabeto.Length)];
            }

            return "STU" + new string(letras);
        }

        // ------------------------------------------------------------------
        // Newsletter do rodape
        // ------------------------------------------------------------------

        /// <summary>
        /// O formulario do rodape tinha action="#" e nunca gravou nada, mas a
        /// tabela ja existia com gente inscrita nela.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Subscribe(string? email, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(email) || !new EmailAddressAttribute().IsValid(email))
            {
                _toast.AddWarningToastMessage(_textos["Please give a valid email address."]);
                return Voltar(returnUrl);
            }

            string limpo = email.Trim().ToLowerInvariant();

            Subscriber? existente = await _context.Subscribers
                .FirstOrDefaultAsync(s => s.Email == limpo);

            if (existente != null)
            {
                if (existente.IsActive)
                {
                    _toast.AddInfoToastMessage(_textos["You are already on the list."]);
                    return Voltar(returnUrl);
                }

                existente.IsActive = true;
                existente.SubscribedAt = DateTime.UtcNow;
            }
            else
            {
                _context.Subscribers.Add(new Subscriber
                {
                    Email = limpo,
                    SubscribedAt = DateTime.UtcNow,
                    IsActive = true
                });
            }

            await _context.SaveChangesAsync();

            _toast.AddSuccessToastMessage(_textos["You are on the list. Welcome."]);

            return Voltar(returnUrl);
        }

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
