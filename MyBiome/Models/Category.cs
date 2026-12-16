using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace MyBiome.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }
        public string? Image { get; set; }

        // Quem tirou a fotografia e sob que licenca, quando ela vem da
        // Wikimedia Commons. Ver Products.Image1Credit.
        public string? ImageCredit { get; set; }
        public List<Products>? Products { get; set; }

        public List<SubCategory>? SubCategories { get; set; }
    }
}
