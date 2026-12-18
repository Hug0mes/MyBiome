using System.Globalization;
using System.Text;

namespace MyBiome.Infrastructure.Conversa
{
    /// <summary>
    /// Le o que o visitante escreveu e decide de que pergunta se trata.
    ///
    /// Nao ha modelo de linguagem nenhum aqui: sao palavras-chave, em
    /// portugues e em ingles, porque o site fala as duas linguas e ninguem
    /// escreve na lingua em que o site esta so por o site estar nela.
    ///
    /// O texto e normalizado antes de se comparar — minusculas, sem acentos,
    /// sem pontuacao — para que "Devoluções?", "devolucoes" e "DEVOLUCAO"
    /// cheguem todas ao mesmo sitio.
    /// </summary>
    public static class LeitorDePerguntas
    {
        /// <summary>
        /// A ordem conta: a primeira linha que bate ganha. As perguntas mais
        /// especificas vem primeiro, senao uma palavra larga como "desconto"
        /// apanha conversas que eram de outra coisa.
        /// </summary>
        private static readonly (Pergunta Pergunta, string[] Palavras)[] Mapa =
        {
            (Pergunta.QuandoRegar, new[]
            {
                "regar", "rega", "regas", "reguei", "agua", "aguar",
                "water", "watering", "thirsty", "o meu jardim", "my garden"
            }),

            (Pergunta.MinhasEncomendas, new[]
            {
                "encomenda", "encomendas", "pedido", "pedidos", "compra", "compras",
                "order", "orders", "entrega", "delivery", "chegou", "chega",
                "onde esta", "where is", "tracking", "seguimento"
            }),

            (Pergunta.Devolucoes, new[]
            {
                "devolver", "devolucao", "devolucoes", "trocar", "troca",
                "return", "returns", "refund", "reembolso",
                "estragada", "partida", "murcha", "damaged", "broken",
                "morreu", "morreram", "died", "dying", "esta a morrer"
            }),

            (Pergunta.DescontoEstudante, new[]
            {
                "estudante", "estudantes", "student", "students",
                "universidade", "university", "escola", "school",
                "desconto", "descontos", "discount", "codigo", "code", "voucher"
            }),

            (Pergunta.Portes, new[]
            {
                "portes", "porte", "envio", "envios", "frete", "expedicao",
                "shipping", "postage", "quanto custa enviar", "custo de envio"
            }),

            (Pergunta.PlantasParaAnimais, new[]
            {
                "gato", "gatos", "cao", "caes", "cadela", "cachorro",
                "animal", "animais", "bicho", "bichos",
                "pet", "pets", "cat", "cats", "dog", "dogs",
                "toxica", "toxicas", "toxic", "venenosa", "poisonous"
            }),

            (Pergunta.PlantasDeSombra, new[]
            {
                "sombra", "escuro", "escura", "sem janela", "sem sol",
                "pouca luz", "low light", "shade", "dark", "no window", "no sun"
            }),

            (Pergunta.PlantasFaceis, new[]
            {
                "facil", "faceis", "simples", "principiante", "principiantes",
                "easy", "easiest", "beginner", "beginners", "low maintenance",
                "nunca tive", "mato tudo", "sempre morrem", "i kill"
            }),

            (Pergunta.Contacto, new[]
            {
                "contacto", "contactar", "contact", "telefone", "phone",
                "email", "morada", "address", "loja fisica",
                "falar com", "talk to", "humano", "human", "pessoa a serio"
            })
        };

        public static Pergunta Ler(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
            {
                return Pergunta.Inicio;
            }

            string limpo = Normalizar(texto);

            if (limpo.Length == 0)
            {
                return Pergunta.Inicio;
            }

            var palavras = limpo.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            foreach (var (pergunta, chaves) in Mapa)
            {
                foreach (var chave in chaves)
                {
                    // Uma chave de varias palavras procura-se no texto todo;
                    // uma chave de uma palavra tem de bater com uma palavra
                    // inteira. Sem esta distincao, "cao" aparecia dentro de
                    // "educacao" e mandava a conversa para os animais.
                    bool bate = chave.Contains(' ')
                        ? limpo.Contains(chave, StringComparison.Ordinal)
                        : palavras.Contains(chave);

                    if (bate)
                    {
                        return pergunta;
                    }
                }
            }

            return Pergunta.NaoPercebi;
        }

        /// <summary>
        /// Minusculas, sem acentos e sem pontuacao, para a comparacao ser
        /// sempre entre iguais.
        /// </summary>
        public static string Normalizar(string texto)
        {
            string decomposto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var construtor = new StringBuilder(decomposto.Length);

            foreach (char letra in decomposto)
            {
                var categoria = CharUnicodeInfo.GetUnicodeCategory(letra);

                if (categoria == UnicodeCategory.NonSpacingMark)
                {
                    continue;   // o acento que a decomposicao separou da letra
                }

                if (char.IsLetterOrDigit(letra))
                {
                    construtor.Append(letra);
                }
                else if (char.IsWhiteSpace(letra) || letra == '-')
                {
                    construtor.Append(' ');
                }
            }

            return string.Join(' ', construtor.ToString()
                .Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
