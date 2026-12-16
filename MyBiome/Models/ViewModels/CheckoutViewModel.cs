using MyBiome.Models;

namespace MyBiome.Models.ViewModels
{
    public class CheckoutViewModel
    {
        public List<CartItem> CartItems { get; set; } = new();

        public Orders Orders { get; set; } = new();

        public decimal Subtotal { get; set; }

        public string? DiscountCode { get; set; }

        public int DiscountPercent { get; set; }

        public decimal DiscountAmount { get; set; }

        public decimal GrandTotal { get; set; }

        public bool TemDesconto => !string.IsNullOrEmpty(DiscountCode) && DiscountAmount > 0;
    }
}
