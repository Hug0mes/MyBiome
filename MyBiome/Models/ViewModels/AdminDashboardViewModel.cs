namespace MyBiome.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int Produtos { get; set; }
        public int ProdutosActivos { get; set; }
        public int SemStock { get; set; }
        public int Categorias { get; set; }
        public int Encomendas { get; set; }
        public int EncomendasPendentes { get; set; }
        public int Publicacoes { get; set; }
        public int Inscritos { get; set; }
        public int MensagensPorLer { get; set; }
        public int CodigosActivos { get; set; }
    }
}
