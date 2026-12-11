namespace BibliotecaApi.UseCases.Livro.DTO;

public class LivroOutputDTO
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Autor { get; set; } = string.Empty;
    public string Isbn { get; set; } = string.Empty;
}
