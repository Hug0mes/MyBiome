namespace MyBiome.Infrastructure
{
    public static class Pedidos
    {
        /// <summary>
        /// Se quem pediu espera JSON em vez de uma pagina.
        ///
        /// Olha-se para os dois cabecalhos porque nem todos chegam: o
        /// X-Requested-With e um costume antigo e ha intermediarios que o
        /// deitam fora, enquanto o Accept e o cabecalho que existe para
        /// isto e passa sempre.
        /// </summary>
        public static bool PedeJson(HttpRequest pedido)
        {
            if (string.Equals(pedido.Headers["X-Requested-With"],
                    "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            string aceita = pedido.Headers.Accept.ToString();

            return aceita.Contains("application/json", StringComparison.OrdinalIgnoreCase);
        }
    }
}
