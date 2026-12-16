namespace MyBiome.Infrastructure
{
    /// <summary>
    /// Guarda no servidor fotografias vindas da Wikimedia Commons.
    ///
    /// Produtos e categorias precisam do mesmo: descarregar, gravar com um
    /// nome unico, e mais tarde apagar sem levar a frente as imagens que
    /// vieram com o projecto. So a pergunta "mais alguem usa este ficheiro?"
    /// e diferente de um caso para o outro, e essa fica com quem sabe
    /// responder.
    /// </summary>
    public class PhotoLibrary
    {
        private readonly PlantPhotoFinder _fotos;
        private readonly IWebHostEnvironment _ambiente;

        public PhotoLibrary(PlantPhotoFinder fotos, IWebHostEnvironment ambiente)
        {
            _fotos = fotos;
            _ambiente = ambiente;
        }

        public string Pasta(string subpasta) =>
            Path.Combine(_ambiente.WebRootPath, "images", subpasta);

        /// <summary>
        /// Descarrega o ficheiro da Commons e grava-o. Devolve o nome com que
        /// ficou, ou null se nao foi possivel.
        /// </summary>
        public async Task<string?> GuardarDaCommons(string titulo, string subpasta, CancellationToken ct = default)
        {
            var descarga = await _fotos.Descarregar(titulo, ct);

            if (descarga == null)
            {
                return null;
            }

            string pasta = Pasta(subpasta);
            Directory.CreateDirectory(pasta);

            string ficheiro = $"{Guid.NewGuid()}_commons{descarga.Value.Extensao}";

            await File.WriteAllBytesAsync(Path.Combine(pasta, ficheiro), descarga.Value.Bytes, ct);

            return ficheiro;
        }

        /// <summary>
        /// "c3af8b4e-1b93-4cbd-a563-fdd70ba18222_commons.jpg" sim,
        /// "1_plant.png" nao.
        ///
        /// As imagens que vieram com o projecto sao partilhadas por varios
        /// produtos, e apagar uma delas deixa todos os outros sem imagem.
        /// </summary>
        public static bool NomeDeCarregamento(string? ficheiro)
        {
            if (string.IsNullOrWhiteSpace(ficheiro))
            {
                return false;
            }

            int underscore = ficheiro.IndexOf('_');

            return underscore == 36 && Guid.TryParse(ficheiro.Substring(0, 36), out _);
        }

        public void Apagar(string ficheiro, string subpasta)
        {
            try
            {
                string caminho = Path.Combine(Pasta(subpasta), Path.GetFileName(ficheiro));

                if (File.Exists(caminho))
                {
                    File.Delete(caminho);
                }
            }
            catch (IOException)
            {
                // Um ficheiro que nao se consegue apagar nao e razao para
                // estragar uma actualizacao que ja esta feita.
            }
        }
    }
}
