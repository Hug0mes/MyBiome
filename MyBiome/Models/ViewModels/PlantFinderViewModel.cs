namespace MyBiome.Models.ViewModels
{
    /// <summary>
    /// Respostas do questionario e plantas sugeridas.
    /// </summary>
    public class PlantFinderViewModel
    {
        public LightNeed? Light { get; set; }

        /// <summary>De quantos em quantos dias o cliente garante que rega.</summary>
        public int? Watering { get; set; }

        public bool? Pets { get; set; }

        public CareLevel? Experience { get; set; }

        public List<PlantMatch> Matches { get; set; } = new List<PlantMatch>();

        /// <summary>Verdadeiro quando o filtro de animais nao deixou nada de fora.</summary>
        public bool PetFilterEmptiedResults { get; set; }
    }

    /// <summary>
    /// Uma planta sugerida, com a pontuacao e as razoes que a justificam.
    /// Mostrar as razoes evita que o resultado pareca sair do nada.
    /// </summary>
    public class PlantMatch
    {
        public Products Product { get; set; } = null!;

        public int Score { get; set; }

        public int MaxScore { get; set; }

        public List<string> Reasons { get; set; } = new List<string>();

        public int Percent => MaxScore == 0 ? 0 : (int)Math.Round(Score * 100.0 / MaxScore);
    }
}
