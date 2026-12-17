# Passar os dados do SQL Server para o PostgreSQL

O `exportar-dados.py` lê a base antiga em LocalDB e escreve um ficheiro SQL
que o PostgreSQL percebe. Foi assim que as 65 plantas, as 8 categorias e a
encomenda passaram do SQL Server para a base nova.

```
pip install pyodbc
python ferramentas/exportar-dados.py dados.sql
psql "ligacao-para-a-base" -v ON_ERROR_STOP=1 -f dados.sql
```

O ficheiro que sai **não entra no repositório**: tem emails e as hashes das
palavras-passe dos utilizadores. O `.gitignore` já o trava.

Para encher a base do Render, usa o *External Database URL* do painel como
ligação. Corre numa transacção — ou entra tudo, ou não entra nada.

Atenção: o ficheiro começa por apagar as tabelas que vai preencher, incluindo
as plantas de exemplo que o primeiro arranque semeia. É isso que se quer numa
base acabada de criar, e é destrutivo numa que já tenha dados a sério.
