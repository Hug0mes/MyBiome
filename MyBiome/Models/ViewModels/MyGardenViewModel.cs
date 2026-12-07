namespace MyBiome.Models.ViewModels
{
    /// <summary>
    /// As plantas que o cliente comprou, com o estado de rega de cada uma.
    /// </summary>
    public class MyGardenViewModel
    {
        public List<GardenPlant> Plants { get; set; } = new List<GardenPlant>();

        public IEnumerable<GardenPlant> NeedingWater => Plants.Where(p => p.NeedsWaterNow);
    }

    public class GardenPlant
    {
        public Products Product { get; set; } = null!;

        /// <summary>Quantas unidades desta planta o cliente ja comprou.</summary>
        public int Quantity { get; set; }

        /// <summary>Data da encomenda mais recente que incluiu esta planta.</summary>
        public DateTime? BoughtOn { get; set; }

        /// <summary>Ultima rega registada, se houver alguma.</summary>
        public DateTime? LastWatered { get; set; }

        /// <summary>
        /// Proxima rega: conta a partir da ultima rega registada ou, se nunca
        /// houve nenhuma, a partir da data da compra.
        /// </summary>
        public DateTime NextWatering
        {
            get
            {
                var partida = LastWatered ?? BoughtOn ?? DateTime.Today;
                return partida.Date.AddDays(Product.WateringIntervalDays);
            }
        }

        public int DaysUntilWatering => (NextWatering.Date - DateTime.Today).Days;

        public bool NeedsWaterNow => DaysUntilWatering <= 0;

        public string WateringLabel
        {
            get
            {
                int dias = DaysUntilWatering;

                if (dias < 0) return $"Atrasada {Math.Abs(dias)} {(Math.Abs(dias) == 1 ? "dia" : "dias")}";
                if (dias == 0) return "Regar hoje";
                if (dias == 1) return "Regar amanha";
                return $"Regar daqui a {dias} dias";
            }
        }
    }
}
