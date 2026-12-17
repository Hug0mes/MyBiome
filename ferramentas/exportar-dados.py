# -*- coding: utf-8 -*-
"""Le a base do LocalDB e escreve um ficheiro SQL que o PostgreSQL percebe.

Serve duas vezes: para encher a base local e, mais tarde, a do Render.
"""
import datetime
import decimal
import io
import sys
import pyodbc

# Pela ordem das chaves estrangeiras: quem e apontado entra primeiro.
TABELAS = [
    "Categories", "SubCategories", "Products",
    "AspNetRoles", "AspNetUsers", "AspNetUserRoles",
    "Orders", "OrderItems",
    "Favorites", "Subscribers", "WateringLogs",
]

ORIGEM = ("Driver={ODBC Driver 17 for SQL Server};"
          "Server=(localdb)\\MSSQLLocalDB;Database=MyBiome2nd;"
          "Trusted_Connection=yes;")


def literal(v):
    if v is None:
        return "NULL"
    if isinstance(v, bool):
        return "true" if v else "false"
    if isinstance(v, (int, float, decimal.Decimal)):
        return str(v)
    if isinstance(v, datetime.datetime):
        # As colunas ficaram "timestamp with time zone". O LocalDB guardou
        # estas datas sem fuso; tomamo-las como UTC, que e o que o site
        # passa a gravar daqui para a frente.
        if v.tzinfo is not None:
            return "'" + v.strftime("%Y-%m-%d %H:%M:%S%z") + "'"
        return "'" + v.strftime("%Y-%m-%d %H:%M:%S") + "+00'"
    if isinstance(v, datetime.date):
        return "'" + v.isoformat() + "+00'"
    if isinstance(v, bytes):
        return "'\\x" + v.hex() + "'"
    return "'" + str(v).replace("'", "''") + "'"


def main(destino):
    ligacao = pyodbc.connect(ORIGEM)

    # O driver nao sabe ler datetimeoffset (o LockoutEnd do Identity) e
    # recusa-se a devolver a linha toda. Lemos os bytes nos e montamos a data.
    def ler_datetimeoffset(bruto):
        if bruto is None:
            return None
        import struct
        partes = struct.unpack("<6hI2h", bruto)
        return datetime.datetime(
            partes[0], partes[1], partes[2], partes[3], partes[4], partes[5],
            partes[6] // 1000,
            datetime.timezone(datetime.timedelta(hours=partes[7], minutes=partes[8])))

    ligacao.add_output_converter(-155, ler_datetimeoffset)
    cursor = ligacao.cursor()
    saida = io.open(destino, "w", encoding="utf-8")

    saida.write("-- Dados vindos do SQL Server LocalDB.\n")
    saida.write("-- Gerado automaticamente; correr uma vez numa base ja migrada.\n")
    saida.write("BEGIN;\n\n")

    # O seed enche a base de plantas de exemplo no primeiro arranque. Saem
    # todas, senao ficavam a somar-se as verdadeiras.
    saida.write("-- Fora as plantas de exemplo que o arranque semeia.\n")
    # Tambem os perfis e utilizadores: as encomendas, os favoritos e os
    # registos de rega apontam para eles pelo Id, e esses Ids sao os do
    # LocalDB. Ficando os do arranque, as chaves estrangeiras nao fechavam.
    for t in ["WateringLogs", "Favorites", "OrderItems", "Orders",
              "Products", "SubCategories", "Categories",
              "AspNetUserRoles", "AspNetUserClaims", "AspNetUserLogins",
              "AspNetUserTokens", "AspNetRoleClaims",
              "AspNetUsers", "AspNetRoles", "Subscribers"]:
        saida.write('DELETE FROM "%s";\n' % t)
    saida.write("\n")

    total = {}
    numericas = set()
    for tabela in TABELAS:
        cursor.execute("SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS "
                       "WHERE TABLE_NAME = ? ORDER BY ORDINAL_POSITION", tabela)
        detalhe = cursor.fetchall()
        colunas = [r[0] for r in detalhe]
        # So as chaves numericas tem contador. As do Identity sao texto
        # (um GUID), e nessas o setval nem existe.
        if any(c == "Id" and t == "int" for c, t in detalhe):
            numericas.add(tabela)
        if not colunas:
            continue

        lista = ", ".join('"%s"' % c for c in colunas)
        cursor.execute("SELECT %s FROM [%s]" % (
            ", ".join("[%s]" % c for c in colunas), tabela))
        linhas = cursor.fetchall()
        total[tabela] = len(linhas)
        if not linhas:
            continue

        saida.write("-- %s: %d\n" % (tabela, len(linhas)))
        for linha in linhas:
            valores = ", ".join(literal(v) for v in linha)
            saida.write('INSERT INTO "%s" (%s) VALUES (%s);\n'
                        % (tabela, lista, valores))
        saida.write("\n")

    # As chaves foram inseridas a mao, por isso o contador da tabela ficou
    # para tras: o proximo produto criado no site tentava o Id 1, que ja
    # existe, e rebentava com erro de chave duplicada.
    saida.write("-- Poe os contadores a seguir ao maior Id de cada tabela.\n")
    for tabela in TABELAS:
        if total.get(tabela) and tabela in numericas:
            saida.write(
                "SELECT setval(pg_get_serial_sequence('\"%s\"', 'Id'), "
                "COALESCE((SELECT MAX(\"Id\") FROM \"%s\"), 1), true) "
                "WHERE pg_get_serial_sequence('\"%s\"', 'Id') IS NOT NULL;\n"
                % (tabela, tabela, tabela))

    saida.write("\nCOMMIT;\n")
    saida.close()
    for t, n in total.items():
        print("%-18s %d" % (t, n))


if __name__ == "__main__":
    main(sys.argv[1])
