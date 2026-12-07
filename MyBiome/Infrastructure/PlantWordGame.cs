using System.Globalization;
using System.Text;
using MyBiome.Models;

namespace MyBiome.Infrastructure
{
    /// <summary>Resultado de uma letra numa tentativa.</summary>
    public enum LetterMark
    {
        Miss = 0,
        Present = 1,
        Hit = 2
    }

    /// <summary>
    /// Regras do jogo da palavra do dia. Sem dependencias de base de dados nem
    /// de HTTP, para poder ser usado e testado a parte.
    /// </summary>
    public static class PlantWordGame
    {
        public const int MaxAttempts = 6;
        public const int MinWordLength = 4;
        public const int MaxWordLength = 9;

        /// <summary>
        /// Dia em que o jogo comeca a contar. Serve para numerar os puzzles.
        /// </summary>
        public static readonly DateTime Epoch = new DateTime(2024, 1, 1);

        /// <summary>
        /// Categorias que nao sao plantas. O jogo ignora-as para nao sair
        /// "PREMIUM" ou "TERRACOTTA" como palavra do dia.
        /// </summary>
        private static readonly string[] NonPlantCategories =
        {
            "Pots", "Accessories", "Seeds", "Bulbs", "Tools", "Fertilizer"
        };

        /// <summary>
        /// Palavras que aparecem em nomes de produtos sem serem nomes de planta.
        /// </summary>
        private static readonly HashSet<string> Generic = new HashSet<string>(StringComparer.Ordinal)
        {
            "PLANT", "PLANTS", "TREE", "TREES", "BUSH", "FLOWER", "FLOWERS",
            "SEED", "SEEDS", "MIXED", "COLORS", "COLOURS", "PREMIUM", "ORGANIC",
            "INDOOR", "OUTDOOR", "STYLE", "PIECES", "TOOLS", "CARE", "FOOD",
            "SOIL", "POTTING", "MEDIUM", "SMALL", "LARGE", "COLLECTION", "MINI",

            // Cores de variante: aparecem em nomes como "Orchid (White)" sem
            // serem nomes de planta.
            "WHITE", "BLACK", "PINK", "PURPLE", "ORANGE", "YELLOW", "GREEN", "BLUE"
        };

        /// <summary>
        /// Reserva usada quando o catalogo nao da palavras suficientes, para o
        /// jogo nunca ficar sem resposta do dia.
        /// </summary>
        private static readonly string[] Fallback =
        {
            "FICUS", "POTHOS", "CACTUS", "MONSTERA", "LAVENDER", "JASMINE",
            "ORCHID", "BONSAI", "ALOE", "THYME", "BASIL", "TULIP"
        };

        /// <summary>
        /// Extrai as palavras jogaveis de um catalogo: tokens com inicial
        /// maiuscula (que apanha o nome comum e o genero, deixando de fora os
        /// epitetos em minuscula como "sinensis"), sem acentos, entre
        /// MinWordLength e MaxWordLength letras.
        /// </summary>
        public static List<string> ExtractWords(IEnumerable<Products> products)
        {
            var palavras = new SortedSet<string>(StringComparer.Ordinal);

            foreach (var produto in products)
            {
                if (string.IsNullOrWhiteSpace(produto.Name))
                {
                    continue;
                }

                foreach (var token in produto.Name.Split(new[] { ' ', '(', ')', '/', '-', ',', '.' },
                             StringSplitOptions.RemoveEmptyEntries))
                {
                    if (!char.IsUpper(token[0]))
                    {
                        continue;
                    }

                    string limpa = OnlyLetters(token);

                    if (limpa.Length < MinWordLength || limpa.Length > MaxWordLength)
                    {
                        continue;
                    }

                    if (Generic.Contains(limpa))
                    {
                        continue;
                    }

                    palavras.Add(limpa);
                }
            }

            return palavras.Count > 0 ? palavras.ToList() : Fallback.OrderBy(w => w, StringComparer.Ordinal).ToList();
        }

        /// <summary>Verdadeiro se a categoria nao e de plantas.</summary>
        public static bool IsNonPlantCategory(string? categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                return false;
            }

            return NonPlantCategories.Any(termo =>
                categoryName.Contains(termo, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Numero do puzzle: 1 no dia do Epoch.</summary>
        public static int PuzzleNumber(DateTime day) => (day.Date - Epoch).Days + 1;

        /// <summary>
        /// Palavra do dia. A mesma data da sempre a mesma palavra, por isso
        /// todos os visitantes jogam o mesmo puzzle.
        /// </summary>
        public static string WordOfTheDay(IReadOnlyList<string> pool, DateTime day)
        {
            if (pool.Count == 0)
            {
                throw new ArgumentException("A lista de palavras esta vazia", nameof(pool));
            }

            int indice = PuzzleNumber(day) % pool.Count;

            if (indice < 0)
            {
                indice += pool.Count;
            }

            return pool[indice];
        }

        /// <summary>
        /// Compara uma tentativa com a resposta. Trata letras repetidas como o
        /// Wordle: primeiro marca as que estao no sitio certo e so depois
        /// distribui as restantes, para uma letra que aparece uma vez na
        /// resposta nao aparecer duas vezes a amarelo.
        /// </summary>
        public static LetterMark[] Mark(string guess, string answer)
        {
            if (guess.Length != answer.Length)
            {
                throw new ArgumentException("A tentativa tem de ter o mesmo tamanho da resposta", nameof(guess));
            }

            var marcas = new LetterMark[guess.Length];
            var sobras = new Dictionary<char, int>();

            for (int i = 0; i < answer.Length; i++)
            {
                if (guess[i] == answer[i])
                {
                    marcas[i] = LetterMark.Hit;
                }
                else
                {
                    sobras.TryGetValue(answer[i], out int contagem);
                    sobras[answer[i]] = contagem + 1;
                }
            }

            for (int i = 0; i < guess.Length; i++)
            {
                if (marcas[i] == LetterMark.Hit)
                {
                    continue;
                }

                if (sobras.TryGetValue(guess[i], out int disponiveis) && disponiveis > 0)
                {
                    marcas[i] = LetterMark.Present;
                    sobras[guess[i]] = disponiveis - 1;
                }
                else
                {
                    marcas[i] = LetterMark.Miss;
                }
            }

            return marcas;
        }

        /// <summary>Tira acentos e deixa so letras A-Z, em maiusculas.</summary>
        public static string OnlyLetters(string texto)
        {
            string semAcentos = texto.Normalize(NormalizationForm.FormD);
            var construtor = new StringBuilder(semAcentos.Length);

            foreach (char c in semAcentos)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                {
                    continue;
                }

                char maiuscula = char.ToUpperInvariant(c);

                if (maiuscula >= 'A' && maiuscula <= 'Z')
                {
                    construtor.Append(maiuscula);
                }
            }

            return construtor.ToString();
        }
    }
}
