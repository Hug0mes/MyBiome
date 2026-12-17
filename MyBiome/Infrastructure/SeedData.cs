using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyBiome.Models;
using System;

namespace MyBiome.Infrastructure
{
    public class SeedData
    {
        public static async Task SeedDatabase(DataContext context, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, IConfiguration configuration, bool emDesenvolvimento)
        {
            // Gera a bd
            context.Database.Migrate();

            await SeedRoles(context, roleManager);
            await SeedUsers(context, userManager, configuration, emDesenvolvimento);

            await SeedCategories(context);
            await SeedModel(context);

        }


        private static async Task SeedRoles(DataContext context, RoleManager<IdentityRole> roleManager)
        {
            string[] roles = new string[] { "Admin", "Customer","Super Admin" };

            foreach (string role in roles)
            {
                if (!context.Roles.Any(r => r.Name == role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }

        private const string AdminRole = "Admin";

        private static async Task SeedUsers(DataContext context, UserManager<AppUser> userManager, IConfiguration configuration, bool emDesenvolvimento)
        {
            // Email e password do admin vem da configuracao (user-secrets em dev,
            // variaveis de ambiente em producao).
            string adminEmail = configuration["SeedAdmin:Email"] ?? "admin@mybiome.local";
            string? adminPassword = configuration["SeedAdmin:Password"];

            // Fora de desenvolvimento nao ha password por omissao. Antes havia,
            // e bastava publicar o site para ficar na internet um administrador
            // com uma password que vem escrita no codigo. Mais vale a aplicacao
            // recusar arrancar e dizer o que falta.
            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                if (!emDesenvolvimento)
                {
                    throw new InvalidOperationException(
                        "Falta a definicao SeedAdmin__Password. Em producao a password " +
                        "do administrador tem de vir da configuracao; nao ha valor por omissao.");
                }

                adminPassword = "Admin123!";
            }

            var existing = await userManager.FindByEmailAsync(adminEmail);

            if (existing == null)
            {
                var user = new AppUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    SecurityStamp = Guid.NewGuid().ToString("D")
                };

                var result = await userManager.CreateAsync(user, adminPassword);

                // Sem esta verificacao a criacao falhava em silencio e a loja
                // ficava sem nenhum administrador.
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Nao foi possivel criar o utilizador admin: " +
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }

                existing = user;
            }
            else if (existing.UserName != adminEmail)
            {
                // Corrige contas de admin criadas antes com o UserName "admin",
                // que o formulario de login nunca aceitava por nao ser um email.
                await userManager.SetUserNameAsync(existing, adminEmail);
            }

            if (!await userManager.IsInRoleAsync(existing, AdminRole))
            {
                await userManager.AddToRoleAsync(existing, AdminRole);
            }
        }
        /// <summary>
        /// Categorias e subcategorias da loja. Corre a parte dos produtos, para
        /// uma base que ja tenha produtos mas nenhuma categoria tambem ficar
        /// arrumada. Sem categorias, o filtro lateral da loja nao tem por onde
        /// filtrar e o jogo da planta do dia fica sem palavras.
        /// </summary>
        private static async Task SeedCategories(DataContext context)
        {
            if (context.Categories.Any())
            {
                return;
            }

            // So existem tres imagens de categoria no wwwroot, por isso sao
            // reaproveitadas em vez de apontar para ficheiros que nao existem.
            var estrutura = new (string Categoria, string Imagem, string[] Subcategorias)[]
            {
                ("Indoor Plants", "PlantsCategory.jpg",
                    new[] { "Tropical", "Foliage Plants", "Air Purifying", "Hanging Plants" }),

                ("Outdoor Plants", "PlantsCategory.jpg",
                    new[] { "Garden Plants", "Climbing Plants", "Hedges & Shrubs" }),

                ("Succulents & Cacti", "PlantsCategory.jpg",
                    new[] { "Succulents", "Cacti" }),

                ("Herbs & Aromatics", "Seeds.jpg",
                    new[] { "Culinary Herbs", "Medicinal Herbs" }),

                ("Flowering Plants", "PlantsCategory.jpg",
                    new[] { "Orchids", "Roses", "Seasonal Flowers" }),

                ("Trees & Bonsai", "GardenTolls.jpg",
                    new[] { "Bonsai", "Fruit Trees" })
            };

            foreach (var (nome, imagem, subcategorias) in estrutura)
            {
                var categoria = new Category { Name = nome, Image = imagem };
                context.Categories.Add(categoria);

                foreach (string sub in subcategorias)
                {
                    context.SubCategories.Add(new SubCategory { Name = sub, Category = categoria });
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task SeedModel(DataContext context)
        {
            if (!context.Products.Any())
            {
                // Cada planta entra na subcategoria onde faz sentido, em vez de
                // irem todas parar a "Rose" como acontecia antes.
                SubCategory Procurar(string nome) =>
                    context.SubCategories.First(s => s.Name == nome);

                var folhagem = Procurar("Foliage Plants");
                var purificadoras = Procurar("Air Purifying");
                var suspensas = Procurar("Hanging Plants");
                var tropicais = Procurar("Tropical");
                var cactos = Procurar("Cacti");
                var suculentas = Procurar("Succulents");
                var culinarias = Procurar("Culinary Herbs");


                // Catalogo inicial com perfis de cuidados variados, para o guia
                // de escolha ter respostas diferentes conforme o que o cliente diz.
                var catalogo = new[]
                {
                    new Products { Name = "Ficus Lyrata", Price = 120, Height = "120", Whidh = "40", Stock = 5, SubCategory = folhagem,
                        Light = LightNeed.Indirect, Care = CareLevel.Medium, WateringIntervalDays = 7, PetSafe = false,
                        Description = "Folhas grandes em forma de violino. Gosta de luz forte mas indirecta e nao perdoa correntes de ar frio." },

                    new Products { Name = "Espada-de-Sao-Jorge", Price = 25, Height = "70", Whidh = "20", Stock = 12, SubCategory = purificadoras,
                        Light = LightNeed.Shade, Care = CareLevel.Easy, WateringIntervalDays = 21, PetSafe = false,
                        Description = "Praticamente indestrutivel. Aguenta cantos escuros e semanas sem agua, o que a torna ideal para quem viaja." },

                    new Products { Name = "Jiboia", Price = 18, Height = "40", Whidh = "30", Stock = 15, SubCategory = suspensas,
                        Light = LightNeed.Shade, Care = CareLevel.Easy, WateringIntervalDays = 10, PetSafe = false,
                        Description = "Trepadeira de crescimento rapido que vive bem em prateleiras altas e com pouca luz." },

                    new Products { Name = "Calathea Orbifolia", Price = 35, Height = "50", Whidh = "45", Stock = 6, SubCategory = folhagem,
                        Light = LightNeed.Indirect, Care = CareLevel.Hard, WateringIntervalDays = 4, PetSafe = true,
                        Description = "Folhagem listrada que fecha a noite. Exige humidade alta e rega frequente, mas e segura para gatos e caes." },

                    new Products { Name = "Cato Saguaro", Price = 12, Height = "25", Whidh = "10", Stock = 20, SubCategory = cactos,
                        Light = LightNeed.FullSun, Care = CareLevel.Easy, WateringIntervalDays = 30, PetSafe = true,
                        Description = "Quer sol directo e pouco mais. Regar em excesso e a unica forma de o matar." },

                    new Products { Name = "Monstera Deliciosa", Price = 45, Height = "90", Whidh = "60", Stock = 8, SubCategory = tropicais,
                        Light = LightNeed.Indirect, Care = CareLevel.Easy, WateringIntervalDays = 10, PetSafe = false,
                        Description = "As folhas rasgadas que toda a gente conhece. Cresce depressa e perdoa esquecimentos." },

                    new Products { Name = "Palmeira-areca", Price = 55, Height = "150", Whidh = "70", Stock = 4, SubCategory = purificadoras,
                        Light = LightNeed.Indirect, Care = CareLevel.Medium, WateringIntervalDays = 7, PetSafe = true,
                        Description = "Enche um canto de sala e purifica o ar. Segura para animais domesticos." },

                    new Products { Name = "Alecrim", Price = 9, Height = "30", Whidh = "20", Stock = 25, SubCategory = culinarias,
                        Light = LightNeed.FullSun, Care = CareLevel.Medium, WateringIntervalDays = 5, PetSafe = true,
                        Description = "Aromatica de varanda. Precisa de sol directo e de um vaso que escoe bem." },

                    new Products { Name = "Feto-de-Boston", Price = 22, Height = "45", Whidh = "50", Stock = 7, SubCategory = folhagem,
                        Light = LightNeed.Shade, Care = CareLevel.Hard, WateringIntervalDays = 3, PetSafe = true,
                        Description = "Adora sombra e humidade. Quer a terra sempre humida, por isso nao e para esquecidos." },

                    new Products { Name = "Echeveria", Price = 8, Height = "12", Whidh = "12", Stock = 30, SubCategory = suculentas,
                        Light = LightNeed.FullSun, Care = CareLevel.Easy, WateringIntervalDays = 21, PetSafe = true,
                        Description = "Suculenta em roseta, perfeita para peitoris soalheiros e para quem se esquece de regar." }
                };

                foreach (var planta in catalogo)
                {
                    planta.Status = "Active";
                    planta.Image1 = "1_plant.png";
                    planta.Image2 = "repeat.png";
                    planta.Image3 = "1_plant.png";

                    context.Products.Add(planta);
                }

                await context.SaveChangesAsync();

            }


        }
    }
}