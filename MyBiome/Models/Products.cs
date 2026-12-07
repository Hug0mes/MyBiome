  using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using MyBiome.Infrastructure.Validation;

namespace MyBiome.Models
{
        public class Products
        {
        [Key]
        public int Id { get; set; }
         
        [Required(ErrorMessage = "Please enter a value")]
        public string Name { get; set; }

        [Required, MinLength(4, ErrorMessage = "Minimum length is 2")]
        public string Description { get; set; }

        [Required]     
        public int Price { get; set; }

        public string Status { get; set; }

        public string Height { get; set; }

        public string Whidh { get; set; }

        public int  Stock { get; set; }

        // --- Cuidados da planta ---
        // Usados pelo guia de escolha e pela pagina O Meu Jardim.

        [Display(Name = "Luz")]
        public LightNeed Light { get; set; } = LightNeed.Indirect;

        [Display(Name = "Cuidados")]
        public CareLevel Care { get; set; } = CareLevel.Easy;

        [Display(Name = "Intervalo de rega (dias)")]
        [Range(1, 60, ErrorMessage = "Indique um intervalo entre 1 e 60 dias")]
        public int WateringIntervalDays { get; set; } = 7;

        [Display(Name = "Segura para animais")]
        public bool PetSafe { get; set; }

        public string Image1 { get; set; } = "noimage.png";

        public string Image2 { get; set; } = "noimage.png";

        public string Image3 { get; set; } = "noimage.png";

    
        public int SubCategoryId { get; set; }

        public SubCategory? SubCategory { get; set; }

        [NotMapped]
        public List<SubCategory>? SubCategories { get; set; }
        public List<Favorites>? Favorites { get; set; }
    }
}
