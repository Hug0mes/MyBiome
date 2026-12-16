namespace MyBiome.Models.ViewModels
{
    public class CartViewModel
    {
        public List<CartItem> CartItems { get; set; } = new();

        /// <summary>Soma das linhas, antes do desconto.</summary>
        public decimal Subtotal { get; set; }

        public string? DiscountCode { get; set; }

        public int DiscountPercent { get; set; }

        public decimal DiscountAmount { get; set; }

        /// <summary>O que o cliente paga.</summary>
        public decimal GrandTotal { get; set; }

        public bool TemDesconto => !string.IsNullOrEmpty(DiscountCode) && DiscountAmount > 0;
    }
}
