# Telemovel, troca de lingua, e a loja a construir no Render

Dois commits, que se leem melhor separados.

## Telemovel e lingua

O telemovel e o alvo principal da loja e era onde ela estava pior:

- o cabecalho de cada pagina ocupava 397px dos 812 do ecra, porque o tema
  impunha altura a linha de dentro. Passou a 190px, e as plantas comecam aos
  503px em vez dos 753px;
- o carrinho era uma tabela de seis colunas que so se via arrastando de lado.
  Passou a um cartao por planta;
- a lupa, o carrinho e o menu estavam uns por cima dos outros no canto
  superior direito.

A troca de lingua e um formulario e nao um link, porque grava um cookie: um
link daria uma pagina que muda estado so por ser visitada, e qualquer
pre-carregador do browser trocava a lingua sozinho. So o cookie decide — com o
`Accept-Language` a contar, quem tem o telemovel em portugues nunca via o site
em ingles, mesmo depois de o escolher.

A chave de cada texto e a frase em ingles, por isso o ingles nao precisa de
ficheiro. **Quem mexer no `Textos.pt-PT.resx`:** as chaves nao distinguem
maiusculas, e duas que so difiram nisso anulam-se.

Dois 404 reais: os icones de casa e carrinho do painel nao tinham `asp-action`
e herdavam a accao da pagina onde estavam, por isso em `/Dashboard/Favorites`
iam parar a `/Home/Favorites` e `/Cart/Favorites`.

## Render e PostgreSQL

O build falhava com `dotnet: command not found`. O servico esta criado como
Node, e o Render nao tem runtime nativo para .NET — um servico .NET constroi-se
sempre a partir de um Dockerfile na raiz, e nao havia nenhum.

Mesmo com o build a passar, o site nao arrancava la: a ligacao era
`(localdb)\mssqllocaldb`. Dai o PostgreSQL, com as seis migracoes de T-SQL
substituidas por uma so.

Duas minas que so apareceriam em producao:

- as colunas de data ficam `timestamp with time zone`, e o Npgsql **recusa-se**
  a gravar uma data que nao esteja em UTC. O `DateTime.Now` do checkout
  rebentava a primeira compra de um cliente;
- o arranque criava um administrador com uma password escrita no codigo. Fora
  de desenvolvimento a aplicacao passa a recusar arrancar sem
  `SeedAdmin__Password`.

## Verificado

- as 65 plantas, 8 categorias, 22 subcategorias, 2 utilizadores, a encomenda,
  5 favoritos e 4 subscritores passaram do LocalDB para o PostgreSQL, depois de
  comparar as colunas tabela a tabela;
- compra de ponta a ponta a 375px: encomenda criada com a data em UTC e o
  contador a seguir a encomenda existente. Apagada a seguir;
- `dotnet publish -c Release` limpo nos dois commits, cada um por si.

**Nao verificado:** a imagem Docker nunca foi construida, porque nao ha Docker
na maquina onde isto foi feito. O primeiro build a serio e o do Render.

## Depois do merge

O servico actual e de tipo Node e isso nao se muda depois de criado. Em
*Blueprints > New Blueprint Instance* o `render.yaml` cria o servico em Docker
e a base Postgres ja ligados; depois apaga-se o de Node. E preciso definir o
`SeedAdmin__Password`.

A base gratuita do Render expira 30 dias depois de criada, e o disco do
contentor e apagado a cada publicacao — fotografias carregadas pelo backoffice
nao sobrevivem, so as que estao no repositorio.
