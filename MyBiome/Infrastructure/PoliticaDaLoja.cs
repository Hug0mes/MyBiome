namespace MyBiome.Infrastructure
{
    /// <summary>
    /// Os numeros da loja: prazos, portes, devolucoes, garantia.
    ///
    /// ATENCAO — estes valores sao de partida e tem de ser confirmados pelo
    /// dono da loja. Nao foram dados por ninguem: foram escolhidos para as
    /// paginas nao ficarem com buracos. Tem peso legal (o prazo de livre
    /// resolucao, por exemplo, tem minimo legal na UE), por isso ha que os
    /// rever antes de o site ir para o ar.
    ///
    /// Estao todos aqui e nao espalhados pelo HTML para se mudarem num sitio
    /// so e as paginas nunca se contradizerem.
    /// </summary>
    public static class PoliticaDaLoja
    {
        /// <summary>Portes para Portugal continental.</summary>
        public const decimal PortesContinente = 4.95m;

        /// <summary>A partir deste valor de encomenda, os portes sao gratis.</summary>
        public const decimal PortesGratisAPartirDe = 40m;

        /// <summary>Portes para as ilhas.</summary>
        public const decimal PortesIlhas = 9.95m;

        /// <summary>Portes para o resto da Europa.</summary>
        public const decimal PortesEuropa = 14.95m;

        public const int DiasUteisContinenteMin = 2;
        public const int DiasUteisContinenteMax = 3;
        public const int DiasUteisIlhasMin = 4;
        public const int DiasUteisIlhasMax = 7;
        public const int DiasUteisEuropaMin = 5;
        public const int DiasUteisEuropaMax = 10;

        /// <summary>Prazo para devolver sem dar explicacao.</summary>
        public const int DiasParaDevolver = 14;

        /// <summary>
        /// Prazo para avisar que a planta chegou estragada. Curto de
        /// proposito: uma planta nao espera.
        /// </summary>
        public const int DiasParaReclamarPlantaEstragada = 5;

        /// <summary>Quanto tempo a planta esta garantida depois de chegar.</summary>
        public const int DiasDeGarantiaDaPlanta = 30;

        /// <summary>A percentagem do desconto de estudante.</summary>
        public const int PercentagemEstudante = 15;

        /// <summary>Quantos dias o codigo de estudante dura.</summary>
        public const int DiasDoCodigoDeEstudante = 90;

        public const string Email = "hello@mybiome.pt";
        public const string Telefone = "+351 220 000 000";
        public const string Morada = "Rua das Flores 128, 4050-262 Porto";
        public const string Horario = "Monday to Friday, 9h00 - 18h00";

        /// <summary>
        /// Os enderecos das redes sociais. Vazios de proposito: nao se
        /// inventam contas. O rodape so mostra o icone de quem tiver
        /// endereco aqui, por isso basta preencher a linha para ele
        /// aparecer, e apaga-la para desaparecer.
        /// </summary>
        public const string Facebook = "";
        public const string Instagram = "";
        public const string LinkedIn = "";
        public const string Twitter = "";

        public record Rede(string Nome, string Icone, string Endereco);

        public static IEnumerable<Rede> Redes()
        {
            var todas = new[]
            {
                new Rede("Facebook", "icon-facebook", Facebook),
                new Rede("Instagram", "icon-instagram", Instagram),
                new Rede("LinkedIn", "icon-linkedin", LinkedIn),
                new Rede("Twitter", "icon-twitter", Twitter)
            };

            return todas.Where(r => !string.IsNullOrWhiteSpace(r.Endereco));
        }
    }
}
