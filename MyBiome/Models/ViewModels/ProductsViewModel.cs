using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;

namespace MyBiome.Models
{
    public partial class ProductsViewModel
    {
        public Products Products { get; set; }
        // Nullable de proposito: com Nullable habilitado no projecto, um
        // IFormFile nao-nullable torna-se obrigatorio e obrigava a recarregar
        // as tres imagens sempre que se gravava um produto ja existente.
        public IFormFile? ImageFile1 { get; set; }
        public IFormFile? ImageFile2 { get; set; }
        public IFormFile? ImageFile3 { get; set; }

        public bool RemoverImagem { get; set; }

        public List<Products>? ProductsList { get; set; }
        public List<Category>? Categories { get; set; }
        public List<SubCategory>? subCategories { get; set; }

        public List<Favorites>? favorites { get; set; }

    }
}
