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
        public static async Task SeedDatabase(DataContext context, UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager, IConfiguration configuration)
        {
            // Gera a bd
            context.Database.Migrate();

            await SeedRoles(context, roleManager);
            await SeedUsers(context, userManager, configuration);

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

        private static async Task SeedUsers(DataContext context, UserManager<AppUser> userManager, IConfiguration configuration)
        {
            // Email e password do admin vem da configuracao (user-secrets em dev,
            // variaveis de ambiente em producao). Os valores por omissao servem
            // apenas para arrancar em desenvolvimento.
            string adminEmail = configuration["SeedAdmin:Email"] ?? "admin@mybiome.local";
            string adminPassword = configuration["SeedAdmin:Password"] ?? "Admin123!";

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
        private static async Task SeedModel(DataContext context)
        {
            if (!context.Products.Any())
            {
                Category Plants = new Category { Name = "Plants", Image = "PlantsCategory.jpg" };
                Category Seeds = new Category { Name = "Seeds", Image = "Seeds.jpg" };
                Category GardenItems = new Category { Name = "Garden Items", Image = "GardenTolls.jpg" };

                SubCategory rose = new SubCategory { Name = "Rose", Category = Plants, };
                SubCategory seed2 = new SubCategory { Name = "Small", Category = Seeds, };
                SubCategory seed3 = new SubCategory { Name = "Big", Category = GardenItems, };


                // Catalogo inicial com perfis de cuidados variados, para o guia
                // de escolha ter respostas diferentes conforme o que o cliente diz.
                var catalogo = new[]
                {
                    new Products { Name = "Ficus Lyrata", Price = 120, Height = "120", Whidh = "40", Stock = 5,
                        Light = LightNeed.Indirect, Care = CareLevel.Medium, WateringIntervalDays = 7, PetSafe = false,
                        Description = "Folhas grandes em forma de violino. Gosta de luz forte mas indirecta e nao perdoa correntes de ar frio." },

                    new Products { Name = "Espada-de-Sao-Jorge", Price = 25, Height = "70", Whidh = "20", Stock = 12,
                        Light = LightNeed.Shade, Care = CareLevel.Easy, WateringIntervalDays = 21, PetSafe = false,
                        Description = "Praticamente indestrutivel. Aguenta cantos escuros e semanas sem agua, o que a torna ideal para quem viaja." },

                    new Products { Name = "Jiboia", Price = 18, Height = "40", Whidh = "30", Stock = 15,
                        Light = LightNeed.Shade, Care = CareLevel.Easy, WateringIntervalDays = 10, PetSafe = false,
                        Description = "Trepadeira de crescimento rapido que vive bem em prateleiras altas e com pouca luz." },

                    new Products { Name = "Calathea Orbifolia", Price = 35, Height = "50", Whidh = "45", Stock = 6,
                        Light = LightNeed.Indirect, Care = CareLevel.Hard, WateringIntervalDays = 4, PetSafe = true,
                        Description = "Folhagem listrada que fecha a noite. Exige humidade alta e rega frequente, mas e segura para gatos e caes." },

                    new Products { Name = "Cato Saguaro", Price = 12, Height = "25", Whidh = "10", Stock = 20,
                        Light = LightNeed.FullSun, Care = CareLevel.Easy, WateringIntervalDays = 30, PetSafe = true,
                        Description = "Quer sol directo e pouco mais. Regar em excesso e a unica forma de o matar." },

                    new Products { Name = "Monstera Deliciosa", Price = 45, Height = "90", Whidh = "60", Stock = 8,
                        Light = LightNeed.Indirect, Care = CareLevel.Easy, WateringIntervalDays = 10, PetSafe = false,
                        Description = "As folhas rasgadas que toda a gente conhece. Cresce depressa e perdoa esquecimentos." },

                    new Products { Name = "Palmeira-areca", Price = 55, Height = "150", Whidh = "70", Stock = 4,
                        Light = LightNeed.Indirect, Care = CareLevel.Medium, WateringIntervalDays = 7, PetSafe = true,
                        Description = "Enche um canto de sala e purifica o ar. Segura para animais domesticos." },

                    new Products { Name = "Alecrim", Price = 9, Height = "30", Whidh = "20", Stock = 25,
                        Light = LightNeed.FullSun, Care = CareLevel.Medium, WateringIntervalDays = 5, PetSafe = true,
                        Description = "Aromatica de varanda. Precisa de sol directo e de um vaso que escoe bem." },

                    new Products { Name = "Feto-de-Boston", Price = 22, Height = "45", Whidh = "50", Stock = 7,
                        Light = LightNeed.Shade, Care = CareLevel.Hard, WateringIntervalDays = 3, PetSafe = true,
                        Description = "Adora sombra e humidade. Quer a terra sempre humida, por isso nao e para esquecidos." },

                    new Products { Name = "Echeveria", Price = 8, Height = "12", Whidh = "12", Stock = 30,
                        Light = LightNeed.FullSun, Care = CareLevel.Easy, WateringIntervalDays = 21, PetSafe = true,
                        Description = "Suculenta em roseta, perfeita para peitoris soalheiros e para quem se esquece de regar." }
                };

                foreach (var planta in catalogo)
                {
                    planta.Status = "Active";
                    planta.Image1 = "1_plant.png";
                    planta.Image2 = "repeat.png";
                    planta.Image3 = "1_plant.png";
                    planta.SubCategory = rose;

                    context.Products.Add(planta);
                }

                await context.SaveChangesAsync();

            }


        }
    }
}