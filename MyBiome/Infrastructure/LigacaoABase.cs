using Npgsql;

namespace MyBiome.Infrastructure
{
    /// <summary>
    /// A ligacao a base de dados, venha ela na forma que vier.
    /// </summary>
    public static class LigacaoABase
    {
        /// <summary>
        /// O Render entrega a base de dados como um endereco
        /// (postgresql://utilizador:senha@maquina:5432/nome), que e o formato
        /// do psql. O Npgsql nao percebe esse formato: quer
        /// "Host=...;Port=...;Username=...;Password=...;Database=...".
        ///
        /// Sem esta conversao a aplicacao arrancava, tentava ligar-se e morria
        /// com "Format of the initialization string does not conform to
        /// specification", que nao diz nada a quem a le.
        ///
        /// Uma ligacao ja escrita em chave=valor passa por aqui sem ser tocada,
        /// para o mesmo codigo servir em casa e no Render.
        /// </summary>
        public static string Normalizar(string? ligacao)
        {
            if (string.IsNullOrWhiteSpace(ligacao))
            {
                throw new InvalidOperationException(
                    "Falta a ligacao a base de dados. Em producao define " +
                    "ConnectionStrings__DefaultConnection ou DATABASE_URL.");
            }

            ligacao = ligacao.Trim();

            bool eEndereco = ligacao.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                          || ligacao.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

            if (!eEndereco)
            {
                return ligacao;
            }

            var endereco = new Uri(ligacao);
            var partes = endereco.UserInfo.Split(':', 2);

            var construtor = new NpgsqlConnectionStringBuilder
            {
                Host = endereco.Host,
                Port = endereco.IsDefaultPort ? 5432 : endereco.Port,
                Database = endereco.AbsolutePath.TrimStart('/'),
                Username = Uri.UnescapeDataString(partes[0]),
                Password = partes.Length > 1 ? Uri.UnescapeDataString(partes[1]) : string.Empty,

                // O Render so aceita ligacoes cifradas, e nao apresenta um
                // certificado que o Npgsql consiga validar sozinho.
                SslMode = SslMode.Require,
                TrustServerCertificate = true
            };

            return construtor.ConnectionString;
        }
    }
}
