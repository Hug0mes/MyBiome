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
    /// Textos em portugues para os enums acima, para nao andarem espalhados
    /// pelas vistas.
    /// </summary>
    public static class PlantCareText
    {
        public static string Describe(LightNeed light) => light switch
        {
            LightNeed.Shade => "Sombra ou pouca luz",
            LightNeed.Indirect => "Luz indirecta",
            LightNeed.FullSun => "Sol directo",
            _ => "Desconhecido"
        };

        public static string Describe(CareLevel care) => care switch
        {
            CareLevel.Easy => "Facil de cuidar",
            CareLevel.Medium => "Cuidados medios",
            CareLevel.Hard => "Exigente",
            _ => "Desconhecido"
        };

        public static string DescribeWatering(int intervalDays)
        {
            if (intervalDays <= 4) return "Regar de 3 em 3 dias";
            if (intervalDays <= 7) return "Regar uma vez por semana";
            if (intervalDays <= 14) return "Regar de 2 em 2 semanas";
            return $"Regar de {intervalDays} em {intervalDays} dias";
        }
    }
}
