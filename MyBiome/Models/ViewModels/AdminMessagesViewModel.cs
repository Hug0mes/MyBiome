namespace MyBiome.Models.ViewModels
{
    public class AdminMessagesViewModel
    {
        public List<ContactMessage> Mensagens { get; set; } = new();
        public List<Subscriber> Inscritos { get; set; } = new();
        public List<DiscountCode> Codigos { get; set; } = new();
    }
}
