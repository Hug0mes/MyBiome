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


                for (int i = 1; i <= 10; i++)
                {
                    // Crie um novo produto
                    Products newProduct = new Products
                    {
                        Name = "Ficus Lyrata Plant " + i.ToString(),
                        Description = "This is a popular and stylish indoor plant with large, shiny leaves shaped like a violin. The plant has an average height of 1 meter and is native to West Africa. The Ficus Lyrata is an easy-to-care-for plant, and is an excellent choice for anyone looking to add a tropical and exotic plant to their home.",
                        Price = 100+(i*i),
                        Status = "Active",
                        Height = "30",
                        Whidh = "10",
                        Stock = 5,
                        Image1 = "repeat.png",
                        Image2 = "1_plant.png",
                        Image3 = "repeat.png",
                        SubCategory = rose
                    };


                    context.Products.Add(newProduct);
                    await context.SaveChangesAsync();
                }

            }


        }
    }
}