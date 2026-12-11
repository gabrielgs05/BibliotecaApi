using BibliotecaApi.Infrastructure.Repositories;
using BibliotecaApi.UseCases.Livro.DTO;

namespace BibliotecaApi.UseCases.Livro;

public class ListarLivrosUC
{
    private readonly LivroRepository _repository = new LivroRepository();

    public async Task<List<LivroOutputDTO>> Execute()
    {
        var livros = await _repository.Listar();

        return livros
            .Select(l => new LivroOutputDTO
            {
                Id = l.Id ?? 0,
                Titulo = l.Titulo,
                Autor = l.Autor,
                Isbn = l.ISBN
            })
            .ToList();
    }
}
