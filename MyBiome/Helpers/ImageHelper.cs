namespace MyBiome.Helpers
{
    public class ImageHelper
    {
        /// <summary>
        /// Endereco da imagem de um produto.
        ///
        /// Quando nao ha imagem, devolve um desenho gerado a partir do nome da
        /// planta. Antes apontava para "no-image.png", um ficheiro que nunca
        /// existiu em wwwroot, por isso o produto ficava com o icone de imagem
        /// partida do browser.
        /// </summary>
        /// <param name="ImageName">Nome do ficheiro gravado no produto.</param>
        /// <param name="FolderName">Pasta dentro de wwwroot/images.</param>
        /// <param name="PlantName">
        /// Nome da planta, para o desenho de recurso. Sem ele o desenho sai
        /// generico, que e o que acontece nas imagens que nao sao de produtos.
        /// </param>
        static public string GetImageLink(string? ImageName, string FolderName = "", string? PlantName = null)
        {
            if (SemImagem(ImageName))
            {
                return "/ProductPhotos/Placeholder?nome=" +
                       System.Net.WebUtility.UrlEncode(PlantName ?? "Planta");
            }

            FolderName += FolderName != "" ? "/" : "";

            return "~/images/" + FolderName + ImageName;
        }

        /// <summary>
        /// "noimage.png" e o valor por omissao do modelo e nunca correspondeu
        /// a nenhum ficheiro.
        /// </summary>
        private static bool SemImagem(string? nome) =>
            string.IsNullOrWhiteSpace(nome) ||
            nome.Equals("noimage.png", StringComparison.OrdinalIgnoreCase) ||
            nome.Equals("no-image.png", StringComparison.OrdinalIgnoreCase);
    }
}
