namespace MyBiome.Infrastructure.Conversa
{
    /// <summary>
    /// As perguntas que o assistente sabe responder.
    ///
    /// E uma lista fechada de proposito. O assistente nao adivinha: ou
    /// reconhece a pergunta e vai buscar a resposta a base de dados, ou diz
    /// que nao sabe e mostra o que sabe. Nunca inventa um numero de
    /// encomenda nem uma data de entrega.
    /// </summary>
    public enum Pergunta
    {
        /// <summary>A primeira coisa que o assistente diz, sem ninguem perguntar.</summary>
        Inicio,

        MinhasEncomendas,
        QuandoRegar,
        Portes,
        Devolucoes,
        DescontoEstudante,
        PlantasParaAnimais,
        PlantasFaceis,
        PlantasDeSombra,

        /// <summary>Cuidados de uma planta nomeada no texto.</summary>
        CuidadosDaPlanta,

        Contacto,

        /// <summary>Nao reconheceu. Nao e um erro: e uma resposta honesta.</summary>
        NaoPercebi
    }
}
