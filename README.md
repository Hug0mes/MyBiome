# MyBiome - Sua Loja Online de Plantas
<p align="center">
  <img src="https://user-images.githubusercontent.com/79423600/209196127-618c72f5-45d9-46c0-8863-f3ca9538f7b2.png" alt="Logo MyBiome" width="500px">
</p>
Bem-vindo(a) ao repositório GitHub da MyBiome - uma loja online especializada na venda de plantas para tornar o seu ambiente mais verde e vivo! Aqui você encontrará todas as informações necessárias para entender e contribuir com o nosso projeto.

## Sobre a MyBiome

A MyBiome é uma loja online dedicada a fornecer uma variedade de plantas de alta qualidade para os amantes da natureza. Acreditamos que ter plantas em casa ou no escritório pode trazer inúmeros benefícios para o bem-estar e criar um ambiente mais agradável. Nossa missão é tornar a compra de plantas online conveniente, acessível e confiável para todos.

## Características Principais

- **Ampla Seleção de Plantas:** Oferecemos uma variedade de plantas, desde suculentas e cactos até samambaias exuberantes e árvores frutíferas. Temos opções para todos os gostos e necessidades.
- **Qualidade Garantida:** Trabalhamos com produtores confiáveis e experientes para fornecer plantas saudáveis, cultivadas com cuidado e inspecionadas para garantir a melhor qualidade.
- **Envio Rápido e Seguro:** Embalamos cuidadosamente as plantas para garantir que elas cheguem em perfeitas condições. Nossa equipe se dedica a enviar os pedidos de forma rápida e segura.
- **Guia de Cuidados:** Cada planta vem com um guia de cuidados detalhado, para que você saiba exatamente como cuidar dela e garantir que ela cresça e floresça.
- **Atendimento ao Cliente:** Nossa equipe de atendimento ao cliente está sempre pronta para ajudar. Se você tiver alguma dúvida ou precisar de assistência, entre em contato conosco. Sua satisfação é nossa prioridade.

## Pôr a correr

A loja usa **PostgreSQL**. Deixou de usar SQL Server LocalDB porque o Render,
onde o site está alojado, não o consegue alcançar: o LocalDB só existe em
Windows e liga-se por autenticação integrada.

A ligação vem da definição `ConnectionStrings:DefaultConnection`, e aceita as
duas formas — a do Npgsql (`Host=...;Username=...`) e o endereço que o Render
entrega (`postgresql://utilizador:senha@maquina/base`).

### Em casa, contra um PostgreSQL local

Esta máquina já tem tudo montado: PostgreSQL 17, uma base `mybiome` e um
utilizador `mybiome` que é dono dela. A ligação verdadeira está nos
*user secrets* do projecto, não no `appsettings.json` — esse vai para o
GitHub e por isso só tem um valor de exemplo.

```
dotnet run --project MyBiome
```

Para a montar noutro computador:

```
psql -U postgres -c "CREATE ROLE mybiome LOGIN PASSWORD 'a-que-escolheres'"
psql -U postgres -c "CREATE DATABASE mybiome OWNER mybiome ENCODING 'UTF8'"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mybiome;Username=mybiome;Password=a-que-escolheres" --project MyBiome
```

As tabelas são criadas no primeiro arranque, pelas migrações.

### Em casa, contra a base verdadeira

Dá jeito para não instalar nada. Copia a ligação do painel do Neon e põe-na
numa variável de ambiente antes de arrancar:

```
$env:ConnectionStrings__DefaultConnection = "postgresql://..."
dotnet run --project MyBiome
```

Atenção: é a base verdadeira do site. O que apagares aqui, apagas lá.

## A base de dados fica no Neon

O site está no Render mas a base não, e isso é de propósito: a base gratuita
do Render **expira 30 dias depois de criada**. O [Neon](https://neon.com) dá
PostgreSQL gratuito sem prazo e sem cartão — 1 GB, que para 65 produtos e as
encomendas sobra.

No painel do Neon, em *Connection string*, o endereço tem esta forma:

```
postgresql://utilizador:senha@ep-qualquer-coisa.eu-central-1.aws.neon.tech/neondb?sslmode=require
```

Copia-o tal e qual para a variável `ConnectionStrings__DefaultConnection`. A
aplicação converte-o sozinha para o formato que o Npgsql percebe, e ignora o
que vem depois do `?`.

A computação do Neon adormece ao fim de 5 minutos parada e acorda sozinha na
ligação seguinte, o que faz a primeira visita do dia demorar uns segundos a
mais. O plano gratuito não tem cópias de segurança automáticas.

## Publicar no Render

O Render não tem suporte nativo para .NET — só Node, Python, Ruby, Go, Rust e
Elixir. Um serviço .NET constrói-se sempre a partir de um `Dockerfile`, e é
por isso que existe um na raiz do repositório.

O serviço tem de ser do tipo **Docker**. Criado como Node, o comando de build
não encontra o `dotnet` e a publicação falha antes de compilar o que quer que
seja. O tipo de um serviço não se muda depois de criado: é preciso criar outro.

O `render.yaml` descreve o serviço; em *Blueprints > New Blueprint Instance* o
Render cria-o e pergunta os valores que faltam.

Variáveis que o serviço precisa:

| Variável | Para quê |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | A ligação à base do Neon, copiada do painel dele. |
| `SeedAdmin__Password` | A palavra-passe do primeiro administrador. **Sem ela a aplicação recusa arrancar fora de desenvolvimento**, para não ficar online um admin com a palavra-passe que está no código. |
| `SeedAdmin__Email` | O email desse administrador. Por omissão `admin@mybiome.local`. |

Nada de `PORT`: o Render define-a sozinho e o `Dockerfile` lê-a no arranque.
Fixada à mão, o site arranca numa porta que o Render não está a ouvir e a
publicação fica *unhealthy* sem erro visível.

### O que não sobrevive a uma publicação

O disco do contentor é apagado a cada publicação. As fotografias carregadas
pelo backoffice ficam em `wwwroot/images/products`, dentro do contentor, e
desaparecem. Só as imagens que estão no repositório se mantêm. Para guardar
ficheiros a sério é preciso um disco do Render ou um serviço de armazenamento.

A base, essa, sobrevive: está fora do Render.

## Como Contribuir

Agradecemos seu interesse em contribuir para o desenvolvimento contínuo da MyBiome. Se você quiser ajudar a melhorar nossa loja online, siga as etapas abaixo:

1. Faça um fork deste repositório e clone-o para o seu ambiente de desenvolvimento.
2. Crie um novo branch para suas modificações: `git checkout -b minha-contribuicao`
3. Faça as alterações desejadas e adicione-as ao seu commit: `git add .`
4. Faça o commit das suas alterações: `git commit -m "Minha contribuição"`
5. Envie as alterações para o seu fork: `git push origin minha-contribuicao`
6. Abra um pull request neste repositório original, explicando suas modificações e como elas beneficiam a MyBiome.

Agradecemos antecipadamente por qualquer contribuição que você fizer!

## Licença

Este projeto está licenciado sob a Licença MIT. Para obter mais detalhes, consulte o arquivo [LICENSE](LICENSE).

---

Obrigado por visitar o repositório da MyBiome! Esperamos que você encontre tudo o que precisa para se envolver e contribuir com a nossa loja online. Sinta-se à vontade para explorar nossos produtos e fazer parte da nossa comunidade verde!
