using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyBiome.Helpers;
using MyBiome.Infrastructure;
using MyBiome.Models;
using System.Security.Claims;
using NToastNotify;
using MyBiome.Helpers;
using Microsoft.AspNetCore.Identity;

using Microsoft.AspNetCore.Authorization;

namespace MyBiome.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly DataContext _context;
        private readonly IWebHostEnvironment _appEnvironment;
        private readonly IToastNotification _toastNotification;
        private readonly string _imageFolder;


        public ProductsController(DataContext context, IWebHostEnvironment appEnvironment, IToastNotification toastNotification, UserManager<AppUser> userManager)
        {
            _context = context;
            _appEnvironment = appEnvironment;
            _toastNotification = toastNotification;
            _imageFolder = Path.Combine(_appEnvironment.WebRootPath, "images\\Products");
            _userManager = userManager;
        }


        // GET: Products
        public IActionResult Index()
        {
            List<Products> products = _context.Products
                .Include(p => p.SubCategory)
                .Include(p => p.SubCategory.Category).ToList();
            return View(products);
        }

        // GET: Products1
        [AllowAnonymous]
        public async Task<IActionResult> ListProducts(string? searchString, int? categoryId, int? subCategoryId, int sortOption = 1)
        {
            // A filtragem e feita aqui, em SQL. Antes a vista recebia todos os
            // produtos e escondia-os em Razor, o que obrigava a recarregar a
            // pagina inteira a cada pesquisa.
            ProductsViewModel viewModel = new ProductsViewModel()
            {
                ProductsList = await FiltrarProdutos(searchString, categoryId, subCategoryId, sortOption),
                Categories = await _context.Categories.ToListAsync()
            };

            ViewBag.SearchString = searchString;
            ViewBag.CategoryId = categoryId;
            ViewBag.SortOption = sortOption;
            ViewBag.SubCategoryId = subCategoryId;
            ViewData["Favoritos"] = await FavoritosDoUtilizador();
            ViewData["ReturnUrl"] = UrlDaLista(searchString, categoryId, subCategoryId, sortOption);

            return View(viewModel);
        }

        /// <summary>
        /// A mesma pesquisa, mas devolve so a grelha de produtos, para a pagina
        /// a trocar sem recarregar.
        ///
        /// Devolve HTML e nao JSON de proposito: a grelha e o _ProductGrid, o
        /// mesmo partial que o servidor usa no primeiro carregamento. Com JSON
        /// o desenho do cartao ficava escrito duas vezes, em Razor e em
        /// JavaScript, e as duas copias acabavam por divergir.
        /// </summary>
        [AllowAnonymous]
        public async Task<IActionResult> SearchProducts(string? searchString, int? categoryId, int? subCategoryId, int sortOption = 1)
        {
            var produtos = await FiltrarProdutos(searchString, categoryId, subCategoryId, sortOption);

            // Depois de meter no carrinho, a pessoa volta para a lista como a
            // tinha, nao para este endereco, que so devolve um pedaco de HTML.
            ViewData["ReturnUrl"] = UrlDaLista(searchString, categoryId, subCategoryId, sortOption);
            ViewData["Favoritos"] = await FavoritosDoUtilizador();

            return PartialView("_ProductGrid", produtos);
        }

        /// <summary>
        /// Os ids que esta pessoa tem nos favoritos, para o coracao ja
        /// aparecer cheio em vez de so mudar depois de se carregar nele.
        /// </summary>
        private async Task<HashSet<int>> FavoritosDoUtilizador()
        {
            if (!User.Identity?.IsAuthenticated ?? true)
            {
                return new HashSet<int>();
            }

            string userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

            List<int> ids = await _context.Favorites
                .AsNoTracking()
                .Where(f => f.CostumerId == userId)
                .Select(f => f.ProductId)
                .ToListAsync();

            return ids.ToHashSet();
        }

        private string UrlDaLista(string? searchString, int? categoryId, int? subCategoryId, int sortOption) =>
            Url.Action(nameof(ListProducts), "Products",
                new { searchString, categoryId, subCategoryId, sortOption }) ?? "/";

        private async Task<List<Products>> FiltrarProdutos(string? searchString, int? categoryId, int? subCategoryId, int sortOption)
        {
            IQueryable<Products> query = _context.Products
                .Include(p => p.SubCategory)
                .ThenInclude(s => s!.Category)
                .Where(p => p.Status == "Active");

            // A pagina das categorias liga tanto a categoria inteira como a
            // cada subcategoria, por isso os dois filtros existem.
            if (subCategoryId.HasValue)
            {
                query = query.Where(p => p.SubCategoryId == subCategoryId.Value);
            }
            else if (categoryId.HasValue)
            {
                query = query.Where(p => p.SubCategory != null && p.SubCategory.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchString))
            {
                string termo = searchString.Trim();

                // Se o termo for um numero, procura tambem pelo preco exacto.
                int? preco = int.TryParse(termo, out int valor) ? valor : null;

                // Like em vez de Contains: corre em SQL e usa a collation da
                // base, que ignora maiusculas e minusculas. O Contains anterior
                // era sensivel a caixa, por isso "monstera" nao encontrava nada.
                query = query.Where(p =>
                    EF.Functions.Like(p.Name, $"%{termo}%")
                    || (p.SubCategory != null && EF.Functions.Like(p.SubCategory.Name, $"%{termo}%"))
                    || (p.SubCategory != null && p.SubCategory.Category != null
                        && EF.Functions.Like(p.SubCategory.Category.Name, $"%{termo}%"))
                    || (preco != null && p.Price == preco));
            }

            query = sortOption switch
            {
                2 => query.OrderBy(p => p.Price),
                3 => query.OrderByDescending(p => p.Price),
                4 => query.OrderBy(p => p.Name),
                5 => query.OrderByDescending(p => p.Name),
                _ => query.OrderByDescending(p => p.Id)
            };

            return await query.ToListAsync();
        }

        [AllowAnonymous]
        public IActionResult Category()
        {

            List<Category> categories = _context.Categories
                .AsNoTracking()
                .Include(c => c.SubCategories)
                .OrderBy(c => c.Name)
                .ToList();

            // Quantas plantas tem cada categoria. Contadas pela subcategoria,
            // que e por onde os produtos estao de facto ligados: a navegacao
            // Category.Products existe no modelo mas nunca foi preenchida.
            Dictionary<int, int> quantas = _context.Products
                .AsNoTracking()
                .Where(p => p.Status == "Active")
                .Include(p => p.SubCategory)
                .Where(p => p.SubCategory != null)
                .GroupBy(p => p.SubCategory!.CategoryId)
                .Select(g => new { CategoryId = g.Key, Total = g.Count() })
                .ToDictionary(x => x.CategoryId, x => x.Total);

            ViewData["Quantas"] = quantas;

            return View(categories);
        }

        // GET: Products/Details/5
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.SubCategory)
                .Include(p => p.SubCategory.Category)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            ViewData["Favoritos"] = await FavoritosDoUtilizador();

            return View(product);
        }

        private List<Category> GetCategories()
        {
            return _context.Categories.ToList();
        }

        // GET: Products/Create
        public IActionResult Create()
        {
            //IEnumerable<SelectListItem> scatList = DBHelper.FillSubCategories(_context);
            //ViewBag.scatList = scatList;
            ViewBag.scatList = _context.SubCategories
               .Select(x => new SelectListItem
               {
                   Value = x.Id.ToString(),
                   Text = x.Name
               })
               .ToList();
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductsViewModel ProductsVM)
        {

            if (ModelState.IsValid)
            {

                await SaveProduct(ProductsVM);
                _toastNotification.AddSuccessToastMessage($"Products {ProductsVM.Products.Name} Insert successfully");
                _context.SaveChanges();


                return RedirectToAction(nameof(Index));
            }


            return View(ProductsVM);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            // Obtenha o produto pelo ID do banco de dados
            var product = _context.Products.Find(id);

            if (product == null)
            {
                return NotFound();
            }

            // Crie o objeto ProductsViewModel e defina suas propriedades com os dados do produto
            var viewModel = new ProductsViewModel
            {
                Products = product
            };

            // Preencha a lista de categorias para o dropdown
            ViewBag.scatList = _context.SubCategories
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToList();

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAsync(ProductsViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                // AsNoTracking de proposito: o SaveProduct faz Update com a
                // instancia que veio do formulario, e o EF recusa seguir duas
                // instancias da mesma linha ao mesmo tempo.
                var original = await _context.Products
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == viewModel.Products.Id);

                if (original == null)
                {
                    return NotFound();
                }

                // O formulario nao reenvia os nomes das imagens ja guardadas.
                // Sem isto, o valor por omissao do modelo (noimage.png) entrava
                // na base de dados e as imagens do produto desapareciam.
                if (viewModel.ImageFile1 == null && !viewModel.RemoverImagem)
                {
                    viewModel.Products.Image1 = original.Image1;
                }

                if (viewModel.ImageFile2 == null && !viewModel.RemoverImagem)
                {
                    viewModel.Products.Image2 = original.Image2;
                }

                if (viewModel.ImageFile3 == null && !viewModel.RemoverImagem)
                {
                    viewModel.Products.Image3 = original.Image3;
                }

                if (await SaveProduct(viewModel))
                {
                    _toastNotification.AddSuccessToastMessage($"Produto {viewModel.Products.Name} gravado");
                    return RedirectToAction("Index");
                }

                // O SaveProduct engole as excepcoes e devolve false. Sem esta
                // verificacao o utilizador era reencaminhado como se tivesse
                // gravado.
                ModelState.AddModelError(string.Empty, "Nao foi possivel gravar o produto.");
            }

            // Preencha a lista de categorias para o dropdown
            ViewBag.scatList = _context.SubCategories
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToList();

            return View(viewModel);
        }




        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        [AllowAnonymous]
        public IActionResult Moredetails()
        {

            return View();
        }
        
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var product =  _context.Products.Find(id);
            if (product != null)
            {
                product.Status = "Inactive";
                _context.SaveChanges();
            }
            _toastNotification.AddAlertToastMessage($"status changed to inactive ");
            return RedirectToAction("Index"); // Redireciona para a página principal ou ação desejada após a inativação do produto
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Active(int id)
        {
            var product = _context.Products.Find(id);
            if (product != null)
            {
                product.Status = "Active";
                _context.SaveChanges();
            }
            _toastNotification.AddSuccessToastMessage($"status changed to Active ");
            return RedirectToAction("Index"); // Redireciona para a página principal ou ação desejada após a inativação do produto
        }

        private async Task<bool> SaveProduct(ProductsViewModel ProductsVM)
        {
            try
            {
                // File included?
                string uniqueFileName1 = UploadedFile1(ProductsVM);
                if ((uniqueFileName1 != null) || (ProductsVM.RemoverImagem))
                {
                    // Previous image?
                    if (ProductsVM.Products.Image1 != null)
                    {
                        // remove file
                        string filePath = Path.Combine(_imageFolder, ProductsVM.Products.Image1);
                        System.IO.File.Delete(filePath);

                    }
                    // Set filename image in Artigo
                    ProductsVM.Products.Image1 = uniqueFileName1;

                }

                string uniqueFileName2 = UploadedFile2(ProductsVM);
                if ((uniqueFileName2 != null) || (ProductsVM.RemoverImagem))
                {
                    // Previous image?
                    if (ProductsVM.Products.Image2 != null)
                    {
                        // remove file
                        string filePath = Path.Combine(_imageFolder, ProductsVM.Products.Image2);
                        System.IO.File.Delete(filePath);

                    }
                    // Set filename image in Artigo
                    ProductsVM.Products.Image2 = uniqueFileName2;

                }

                string uniqueFileName3 = UploadedFile3(ProductsVM);
                if ((uniqueFileName3 != null) || (ProductsVM.RemoverImagem))
                {
                    // Previous image?
                    if (ProductsVM.Products.Image3 != null)
                    {
                        // remove file
                        string filePath = Path.Combine(_imageFolder, ProductsVM.Products.Image3);
                        System.IO.File.Delete(filePath);

                    }
                    // Set filename image in Artigo
                    ProductsVM.Products.Image3 = uniqueFileName3;

                }
                // Save Products
                if (ProductsVM.Products.Id == 0)
                {
                    //_context.Entry(Products.Products).State = EntityState.Added;
                    _context.Add(ProductsVM.Products);
                }
                else
                {
                    //_context.Entry(Products.Products).State = EntityState.Modified;
                    _context.Update(ProductsVM.Products);
                }


                // Store everything in db
                await _context.SaveChangesAsync();

                return true;
            }
            catch (Exception)
            {
                // TODO: Handle failure
                return false;
            }
            //catch (DbUpdateConcurrencyException)
            //{
            //}
        }


        private string UploadedFile1(ProductsViewModel ProductsVM)
        {
            string uniqueFileName1 = null;

            if (ProductsVM.ImageFile1 != null)
            {
                System.IO.Directory.CreateDirectory(_imageFolder);
                uniqueFileName1 = Guid.NewGuid().ToString()
                        + "_"
                        + System.IO.Path.GetFileName(ProductsVM.ImageFile1.FileName);
                string filePath = Path.Combine(_imageFolder, uniqueFileName1);
                using var fileStream = new FileStream(filePath, FileMode.Create);
                ProductsVM.ImageFile1.CopyTo(fileStream);
            }
            return uniqueFileName1;
        }

        private string UploadedFile2(ProductsViewModel ProductsVM)
        {
            string uniqueFileName2 = null;

            if (ProductsVM.ImageFile2 != null)
            {
                System.IO.Directory.CreateDirectory(_imageFolder);
                uniqueFileName2 = Guid.NewGuid().ToString()
                        + "_"
                        + System.IO.Path.GetFileName(ProductsVM.ImageFile2.FileName);
                string filePath = Path.Combine(_imageFolder, uniqueFileName2);
                using var fileStream = new FileStream(filePath, FileMode.Create);
                ProductsVM.ImageFile2.CopyTo(fileStream);
            }
            return uniqueFileName2;
        }

        private string UploadedFile3(ProductsViewModel ProductsVM)
        {
            string uniqueFileName3 = null;

            if (ProductsVM.ImageFile3 != null)
            {
                System.IO.Directory.CreateDirectory(_imageFolder);
                uniqueFileName3 = Guid.NewGuid().ToString()
                        + "_"
                        + System.IO.Path.GetFileName(ProductsVM.ImageFile3.FileName);
                string filePath = Path.Combine(_imageFolder, uniqueFileName3);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    ProductsVM.ImageFile3.CopyTo(fileStream);
                }
            }
            return uniqueFileName3;
        }

        [HttpGet]
        public JsonResult GetSubCategories(int categoryId)
        {
            var subcategories = _context.SubCategories.Where(s => s.CategoryId == categoryId).ToList();
            return Json(subcategories);
        }





    }
}
