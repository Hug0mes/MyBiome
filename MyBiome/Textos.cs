namespace MyBiome
{
    /// <summary>
    /// A classe que da nome ao ficheiro de traducoes.
    ///
    /// Nao tem nada dentro, e nem precisa: serve so para o
    /// IHtmlLocalizer&lt;Textos&gt; saber onde ir buscar as palavras, que e ao
    /// Resources/Textos.pt-PT.resx. Fica na raiz do projecto de proposito:
    /// com o ResourcesPath a apontar para "Resources", e o namespace da
    /// classe que diz o nome do ficheiro.
    ///
    /// A chave de cada texto e a propria frase em ingles. Assim o ingles nao
    /// precisa de ficheiro nenhum — sem traducao, devolve-se a chave — e quem
    /// le a vista percebe o que la vai estar sem ir procurar a outro lado.
    /// </summary>
    public class Textos
    {
    }
}
