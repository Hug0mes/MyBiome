using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBiome.Infrastructure;
using MyBiome.Models;
using MyBiome.Models.ViewModels;
using NToastNotify;
using System.Security.Claims;

namespace MyBiome.Controllers
{
    /// <summary>
    /// O blog da loja. Ler e aberto a toda a gente; escrever e so para quem
    /// tem um papel na casa — ver a politica EscreverNoBlog no Program.cs.
    ///
    /// O [AllowAnonymous] esta em cada accao aberta e nao na classe: posto na
    /// classe, ganhava ao [Authorize] das accoes de escrita e deixava
    /// qualquer pessoa publicar.
    /// </summary>
    public class BlogController : Controller
    {
        /// <summary>Politica de quem pode escrever. Usada em varios sitios.</summary>
        public const string PodeEscrever = "EscreverNoBlog";

        private const string Subpasta = "blog";
        private const long TamanhoMaximo = 6 * 1024 * 1024;

        private static readonly string[] ExtensoesAceites = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        private readonly DataContext _context;
        private readonly IWebHostEnvironment _ambiente;
        private readonly IToastNotification _toast;

        public BlogController(DataContext context, IWebHostEnvironment ambiente, IToastNotification toast)
        {
            _context = context;
            _ambiente = ambiente;
            _toast = toast;
        }

        private bool PodeEscreverAqui =>
            User.Identity?.IsAuthenticated == true &&
            User.Claims.Any(c => c.Type == ClaimTypes.Role && c.Value != "Customer");

        private string UtilizadorActual => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        // ------------------------------------------------------------- ler

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            // Quem escreve ve tambem os seus rascunhos, para nao ter de ir ao
            // backoffice so para saber o que ficou por publicar.
            IQueryable<BlogPost> query = _context.BlogPosts.AsNoTracking().Include(p => p.Images);

            if (PodeEscreverAqui)
            {
                string eu = UtilizadorActual;
                query = query.Where(p => p.Published || p.AuthorId == eu);
            }
            else
            {
                query = query.Where(p => p.Published);
            }

            List<BlogPost> publicacoes = await query
                .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt)
                .ToListAsync();

            ViewData["PodeEscrever"] = PodeEscreverAqui;

            return View(publicacoes);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            BlogPost? publicacao = await _context.BlogPosts
                .AsNoTracking()
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (publicacao == null || (!publicacao.Published && !PodeVerRascunho(publicacao)))
            {
                return NotFound();
            }

            ViewData["PodeEscrever"] = PodeEscreverAqui;
            ViewData["PodeEditar"] = PodeMexer(publicacao);

            return View(publicacao);
        }

        private bool PodeVerRascunho(BlogPost p) =>
            PodeEscreverAqui && (p.AuthorId == UtilizadorActual || User.IsInRole("Admin"));

        /// <summary>
        /// Cada um mexe no que escreveu. O Admin mexe em tudo, porque alguem
        /// tem de poder corrigir uma publicacao de quem ja saiu.
        /// </summary>
        private bool PodeMexer(BlogPost p) =>
            PodeEscreverAqui && (p.AuthorId == UtilizadorActual || User.IsInRole("Admin"));

        // --------------------------------------------------------- escrever

        // [HttpGet] e obrigatorio: uma accao sem verbo aceita POST tambem, e
        // estava a apanhar o formulario antes da versao de baixo, que e a que
        // grava. O pedido ia-se embora sem erro nenhum e voltava a pagina de
        // escolha do modelo, como se nada tivesse acontecido.
        [HttpGet]
        [Authorize(Policy = PodeEscrever)]
        public IActionResult Create(PostTemplate? template)
        {
            // Sem modelo escolhido, a pagina mostra os tres a escolher.
            if (template == null)
            {
                return View("Escolher");
            }

            return View(new BlogPostForm { Template = template.Value });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PodeEscrever)]
        public async Task<IActionResult> Create(BlogPostForm form)
        {
            Validar(form);

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var publicacao = new BlogPost
            {
                Title = form.Title.Trim(),
                Template = form.Template,
                Summary = form.Template == PostTemplate.Artigo ? form.Summary?.Trim() : null,
                Body = form.Body.Trim(),
                LinkUrl = LinkSeguro(form.LinkUrl),
                LinkText = string.IsNullOrWhiteSpace(form.LinkText) ? null : form.LinkText.Trim(),
                AuthorId = UtilizadorActual,
                AuthorName = User.Identity?.Name ?? "Equipa MyBiome",
                CreatedAt = DateTime.UtcNow,
                Published = form.Published,
                PublishedAt = form.Published ? DateTime.UtcNow : null
            };

            if (form.Template == PostTemplate.Artigo && form.Cover != null)
            {
                publicacao.CoverImage = await Guardar(form.Cover);
            }

            _context.BlogPosts.Add(publicacao);
            await _context.SaveChangesAsync();

            if (form.Template == PostTemplate.Galeria)
            {
                await GuardarGaleria(publicacao.Id, form, comecarEm: 0);
            }

            _toast.AddSuccessToastMessage(form.Published ? "Publicado." : "Guardado como rascunho.");

            return RedirectToAction(nameof(Details), new { id = publicacao.Id });
        }

        [HttpGet]
        [Authorize(Policy = PodeEscrever)]
        public async Task<IActionResult> Edit(int id)
        {
            BlogPost? publicacao = await _context.BlogPosts
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (publicacao == null)
            {
                return NotFound();
            }

            if (!PodeMexer(publicacao))
            {
                return Forbid();
            }

            return View("Create", new BlogPostForm
            {
                Id = publicacao.Id,
                Template = publicacao.Template,
                Title = publicacao.Title,
                Summary = publicacao.Summary,
                Body = publicacao.Body,
                LinkUrl = publicacao.LinkUrl,
                LinkText = publicacao.LinkText,
                Published = publicacao.Published,
                CoverActual = publicacao.CoverImage,
                FotosActuais = publicacao.Images?.OrderBy(i => i.Ordem).ToList() ?? new List<BlogImage>(),
                AutorActual = publicacao.AuthorName,
                PodeApagar = true
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PodeEscrever)]
        public async Task<IActionResult> Edit(int id, BlogPostForm form)
        {
            BlogPost? publicacao = await _context.BlogPosts
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (publicacao == null)
            {
                return NotFound();
            }

            if (!PodeMexer(publicacao))
            {
                return Forbid();
            }

            Validar(form);

            if (!ModelState.IsValid)
            {
                form.Id = id;
                form.CoverActual = publicacao.CoverImage;
                form.FotosActuais = publicacao.Images?.OrderBy(i => i.Ordem).ToList() ?? new List<BlogImage>();
                form.PodeApagar = true;
                return View("Create", form);
            }

            publicacao.Title = form.Title.Trim();
            publicacao.Summary = form.Template == PostTemplate.Artigo ? form.Summary?.Trim() : null;
            publicacao.Body = form.Body.Trim();
            publicacao.LinkUrl = LinkSeguro(form.LinkUrl);
            publicacao.LinkText = string.IsNullOrWhiteSpace(form.LinkText) ? null : form.LinkText.Trim();

            // Publicar pela primeira vez marca a data; voltar a editar nao a
            // muda, senao a publicacao saltava para o topo a cada correccao
            // de uma virgula.
            if (form.Published && !publicacao.Published)
            {
                publicacao.PublishedAt = DateTime.UtcNow;
            }

            publicacao.Published = form.Published;

            if (publicacao.Template == PostTemplate.Artigo)
            {
                if (form.Cover != null)
                {
                    string? antiga = publicacao.CoverImage;
                    publicacao.CoverImage = await Guardar(form.Cover);
                    ApagarFicheiro(antiga);
                }
                else if (form.RemoverCapa)
                {
                    ApagarFicheiro(publicacao.CoverImage);
                    publicacao.CoverImage = null;
                }
            }

            if (publicacao.Template == PostTemplate.Galeria)
            {
                if (form.ApagarFotos is { Count: > 0 })
                {
                    List<BlogImage> aSair = publicacao.Images?
                        .Where(i => form.ApagarFotos.Contains(i.Id))
                        .ToList() ?? new List<BlogImage>();

                    foreach (BlogImage foto in aSair)
                    {
                        ApagarFicheiro(foto.FileName);
                        _context.BlogImages.Remove(foto);
                    }
                }

                int proxima = (publicacao.Images?.Count ?? 0) + 1;
                await GuardarGaleria(publicacao.Id, form, comecarEm: proxima);
            }

            await _context.SaveChangesAsync();

            _toast.AddSuccessToastMessage("Publicacao actualizada.");

            return RedirectToAction(nameof(Details), new { id = publicacao.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = PodeEscrever)]
        public async Task<IActionResult> Delete(int id)
        {
            BlogPost? publicacao = await _context.BlogPosts
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (publicacao == null)
            {
                return NotFound();
            }

            if (!PodeMexer(publicacao))
            {
                return Forbid();
            }

            ApagarFicheiro(publicacao.CoverImage);

            foreach (BlogImage foto in publicacao.Images ?? new List<BlogImage>())
            {
                ApagarFicheiro(foto.FileName);
            }

            _context.BlogPosts.Remove(publicacao);
            await _context.SaveChangesAsync();

            _toast.AddSuccessToastMessage("Publicacao apagada.");

            return RedirectToAction(nameof(Index));
        }

        // ------------------------------------------------------- bastidores

        private void Validar(BlogPostForm form)
        {
            if (form.Template == PostTemplate.Artigo && string.IsNullOrWhiteSpace(form.Summary))
            {
                ModelState.AddModelError(nameof(form.Summary), "O artigo precisa de uma linha de abertura");
            }

            if (!string.IsNullOrWhiteSpace(form.LinkUrl) && LinkSeguro(form.LinkUrl) == null)
            {
                ModelState.AddModelError(nameof(form.LinkUrl), "So aceitamos links http:// ou https://");
            }

            foreach (IFormFile ficheiro in Enumerable.Repeat(form.Cover, 1).Concat(form.Fotos ?? new List<IFormFile>())
                         .Where(f => f != null)!)
            {
                if (ficheiro.Length > TamanhoMaximo)
                {
                    ModelState.AddModelError(string.Empty, $"{ficheiro.FileName} passa dos 6 MB.");
                }

                if (!ExtensoesAceites.Contains(Path.GetExtension(ficheiro.FileName).ToLowerInvariant()))
                {
                    ModelState.AddModelError(string.Empty, $"{ficheiro.FileName} nao e uma imagem aceite.");
                }
            }
        }

        /// <summary>
        /// Um link escrito por uma pessoa vai parar a um href. Sem esta
        /// verificacao, um "javascript:..." escrito no formulario corria no
        /// browser de quem lesse a publicacao.
        /// </summary>
        private static string? LinkSeguro(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return null;
            }

            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out Uri? uri))
            {
                return null;
            }

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                return null;
            }

            return uri.ToString();
        }

        private async Task<string> Guardar(IFormFile ficheiro)
        {
            string pasta = Path.Combine(_ambiente.WebRootPath, "images", Subpasta);
            Directory.CreateDirectory(pasta);

            // Nome novo e extensao da lista branca: o nome que vem do browser
            // pode trazer caminhos ("../") ou uma extensao executavel.
            string nome = Guid.NewGuid() + Path.GetExtension(ficheiro.FileName).ToLowerInvariant();

            using (var destino = System.IO.File.Create(Path.Combine(pasta, nome)))
            {
                await ficheiro.CopyToAsync(destino);
            }

            return nome;
        }

        private async Task GuardarGaleria(int publicacaoId, BlogPostForm form, int comecarEm)
        {
            if (form.Fotos == null)
            {
                return;
            }

            int ordem = comecarEm;

            for (int i = 0; i < form.Fotos.Count; i++)
            {
                IFormFile ficheiro = form.Fotos[i];

                if (ficheiro == null || ficheiro.Length == 0)
                {
                    continue;
                }

                _context.BlogImages.Add(new BlogImage
                {
                    BlogPostId = publicacaoId,
                    FileName = await Guardar(ficheiro),
                    Caption = form.Legendas != null && i < form.Legendas.Count
                        ? form.Legendas[i]?.Trim()
                        : null,
                    Ordem = ordem++
                });
            }

            await _context.SaveChangesAsync();
        }

        private void ApagarFicheiro(string? nome)
        {
            if (string.IsNullOrWhiteSpace(nome))
            {
                return;
            }

            try
            {
                string caminho = Path.Combine(_ambiente.WebRootPath, "images", Subpasta, Path.GetFileName(nome));

                if (System.IO.File.Exists(caminho))
                {
                    System.IO.File.Delete(caminho);
                }
            }
            catch (IOException)
            {
                // Um ficheiro preso nao justifica estragar a operacao.
            }
        }
    }
}
