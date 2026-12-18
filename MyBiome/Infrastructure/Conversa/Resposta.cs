namespace MyBiome.Infrastructure.Conversa
{
    /// <summary>
    /// Um botao de seguimento. O <paramref name="Envio"/> e o texto que o
    /// botao manda de volta ao assistente quando se carrega nele.
    /// </summary>
    public record Sugestao(string Texto, string Envio);

    /// <summary>
    /// O que o assistente responde: o texto, os botoes que oferece a seguir
    /// e, quando ha uma pagina que responde melhor do que ele, a ligacao
    /// para la.
    /// </summary>
    public record Resposta(
        string Texto,
        IReadOnlyList<Sugestao> Sugestoes,
        string? Ligacao = null,
        string? TextoDaLigacao = null);
}
