namespace MyBiome.Models
{
    /// <summary>
    /// Uma linha do carrinho. Vive so na sessao: nao e uma entidade da base
    /// de dados. Era-o, e cada encomenda gravava as suas linhas duas vezes,
    /// na tabela CartItem e na OrderItems. Quem le as encomendas usa a
    /// OrderItems, por isso a CartItem desapareceu.
    /// </summary>
    public class CartItem
    {
        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal Price { get; set; }

        public int Stock { get; set; }

        public string Image { get; set; } = "noimage.png";

        public decimal Total => Quantity * Price;

        public CartItem()
        {
        }

        public CartItem(Products product)
        {
            ProductId = product.Id;
            Quantity = 1;
            Actualizar(product);
        }

        /// <summary>
        /// Recopia do produto o que pode ter mudado desde que a linha entrou
        /// no carrinho: preco, nome, imagem e stock.
        /// </summary>
        public void Actualizar(Products product)
        {
            ProductName = product.Name;
            Price = product.Price;
            Stock = product.Stock;
            Image = product.Image1;
        }
    }
}
