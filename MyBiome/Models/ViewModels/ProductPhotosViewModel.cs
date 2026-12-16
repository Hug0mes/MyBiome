using MyBiome.Models;

namespace MyBiome.Models.ViewModels
{
    public class ProductPhotosViewModel
    {
        public Products Product { get; set; } = new();

        public IReadOnlyList<PlantPhoto> Photos { get; set; } = Array.Empty<PlantPhoto>();
    }
}
