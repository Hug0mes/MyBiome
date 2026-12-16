using Microsoft.EntityFrameworkCore;
using MyBiome.Models;

namespace MyBiome.Infrastructure
{
    /// <summary>O que o site sabe sobre um codigo que alguem escreveu.</summary>
    public record ResultadoDoDesconto(DiscountCode? Codigo, string? Erro)
    {
        public bool Vale => Codigo != null;
    }

    /// <summary>
    /// Tudo o que decide se um codigo de desconto vale e quanto vale.
    ///
    /// Num sitio so porque a pergunta e feita em tres momentos — ao aplicar
    /// no carrinho, ao desenhar o checkout e ao fechar a encomenda — e as
    /// tres respostas tem de ser iguais.
    /// </summary>
    public class Descontos
    {
        private readonly DataContext _context;

        public Descontos(DataContext context)
        {
            _context = context;
        }

        /// <summary>Procura o codigo e diz se pode ser usado agora.</summary>
        public async Task<ResultadoDoDesconto> Procurar(string? codigo, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return new ResultadoDoDesconto(null, null);
            }

            string limpo = Normalizar(codigo);

            DiscountCode? encontrado = await _context.DiscountCodes
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Code == limpo, ct);

            if (encontrado == null)
            {
                return new ResultadoDoDesconto(null, "We do not know that code.");
            }

            if (!encontrado.PodeSerUsado(DateTime.UtcNow))
            {
                return new ResultadoDoDesconto(null, "That code is no longer valid.");
            }

            return new ResultadoDoDesconto(encontrado, null);
        }

        /// <summary>
        /// Quanto vale sobre este subtotal. Arredondado a dois numeros, para
        /// baixo do lado do cliente nunca: usa-se o arredondamento normal.
        /// </summary>
        public static decimal Valor(decimal subtotal, DiscountCode? codigo)
        {
            if (codigo == null || subtotal <= 0)
            {
                return 0m;
            }

            decimal valor = Math.Round(subtotal * codigo.Percent / 100m, 2, MidpointRounding.AwayFromZero);

            // Nunca mais do que o subtotal, por muito que alguem escreva na
            // percentagem no backoffice.
            return Math.Min(valor, subtotal);
        }

        /// <summary>
        /// Marca o codigo como usado mais uma vez. Chamado so quando a
        /// encomenda fica mesmo gravada.
        /// </summary>
        public async Task RegistarUso(string codigo, CancellationToken ct = default)
        {
            string limpo = Normalizar(codigo);

            DiscountCode? guardado = await _context.DiscountCodes
                .FirstOrDefaultAsync(d => d.Code == limpo, ct);

            if (guardado == null)
            {
                return;
            }

            guardado.TimesUsed += 1;

            // Um codigo de uma pessoa so serve uma vez; fecha-se aqui para
            // nao ficar a ocupar lugar nas contas de quem o quiser validar.
            if (guardado.MaxUses > 0 && guardado.TimesUsed >= guardado.MaxUses)
            {
                guardado.Active = false;
            }
        }

        public static string Normalizar(string codigo) =>
            codigo.Trim().ToUpperInvariant();
    }
}
