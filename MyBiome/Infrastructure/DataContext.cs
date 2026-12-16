using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;    
using MyBiome.Models;

namespace MyBiome.Infrastructure
{
        public class DataContext : IdentityDbContext<AppUser>
        {
                public DataContext(DbContextOptions<DataContext> options) : base(options)
                { }

		public DbSet<Category> Categories { get; set; }

        public DbSet<Employees> Employees { get; set; }

        public DbSet<Customers> Customers { get; set; }

        public DbSet<Orders> Orders { get; set; }

        public DbSet<OrderItems> OrderItems { get; set; }

        public DbSet<Products> Products { get; set; }

        public DbSet<SubCategory> SubCategories { get; set; }

        public DbSet<Suppliers> Suppliers { get; set; }

        public DbSet<Shippers> Shippers { get; set; }

        public DbSet<Favorites> Favorites { get; set; }

        public DbSet<WateringLog> WateringLogs { get; set; }

        public DbSet<BlogPost> BlogPosts { get; set; }

        public DbSet<BlogImage> BlogImages { get; set; }

        // A tabela Subscribers ja existia na base, de uma migracao cujo
        // codigo se perdeu. O modelo e novo.
        public DbSet<Subscriber> Subscribers { get; set; }

        public DbSet<ContactMessage> ContactMessages { get; set; }

        public DbSet<DiscountCode> DiscountCodes { get; set; }


    }
}
