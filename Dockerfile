# O Render nao tem runtime nativo para .NET: Node, Python, Ruby, Go, Rust e
# Elixir arrancam sozinhos, mas um servico .NET constroi-se sempre a partir
# de um Dockerfile na raiz do repositorio. Nao havia nenhum, e e por isso
# que o build falhava antes de chegar a compilar seja o que for.

# ---------- construcao ----------
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

# O csproj sozinho primeiro. Assim a camada dos pacotes so e refeita quando
# as dependencias mudam, e nao a cada alteracao numa vista.
COPY MyBiome/MyBiome.csproj MyBiome/
RUN dotnet restore MyBiome/MyBiome.csproj

COPY MyBiome/ MyBiome/
RUN dotnet publish MyBiome/MyBiome.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

# ---------- execucao ----------
# A imagem normal (Debian) e nao a Alpine: esta traz o ICU, e sem ICU as
# culturas en-GB e pt-PT nao existem — o site ficava sem traducoes e sem
# saber escrever 9,00 contra 9.00.
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

# A porta vem em $PORT e o Render pode muda-la entre arranques, por isso tem
# de ser lida na altura de correr. Fixa na imagem, o servico arrancava numa
# porta que o Render nao estava a ouvir e a deploy ficava "unhealthy".
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} exec dotnet MyBiome.dll"]
