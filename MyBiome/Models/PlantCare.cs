namespace MyBiome.Models
{
    /// <summary>
    /// Quanta luz a planta precisa. Os valores sao ordenados de menos para
    /// mais luz, o que permite comparar proximidade entre duas respostas.
    /// </summary>
    public enum LightNeed
    {
        Shade = 1,
        Indirect = 2,
        FullSun = 3
    }

    /// <summary>
    /// Exigencia de cuidados. Ordenado de mais facil para mais dificil.
    /// </summary>
    public enum CareLevel
    {
        Easy = 1,
        Medium = 2,
        Hard = 3
    }

    /// <summary>
    /// Os textos que o site mostra para os enums acima, num sitio so em vez
    /// de espalhados pelas vistas.
    /// </summary>
    public static class PlantCareText
    {
        public static string Describe(LightNeed light) => light switch
        {
            LightNeed.Shade => "Shade or low light",
            LightNeed.Indirect => "Indirect light",
            LightNeed.FullSun => "Full sun",
            _ => "Unknown"
        };

        public static string Describe(CareLevel care) => care switch
        {
            CareLevel.Easy => "Easy to look after",
            CareLevel.Medium => "Moderate care",
            CareLevel.Hard => "Demanding",
            _ => "Unknown"
        };

        public static string DescribeWatering(int intervalDays)
        {
            if (intervalDays <= 4) return "Water every three days";
            if (intervalDays <= 7) return "Water once a week";
            if (intervalDays <= 14) return "Water every two weeks";
            return $"Water every {intervalDays} days";
        }
    }
}
