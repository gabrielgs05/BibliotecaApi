using BibliotecaApi.Domain.Entities;
using BibliotecaApi.Infrastructure.Repositories;
using BibliotecaApi.UseCases.Livro.DTO;

namespace BibliotecaApi.UseCases.Livro;

public class CadastrarLivroUC
{
    private readonly LivroRepository _repository = new LivroRepository();

    public async Task<int> Execute(CadastrarLivroInputDTO input)
    {
        var livro = new LivroEntity();
        livro.Cadastrar(input.Titulo, input.Autor, input.ISBN);

        return await _repository.Cadastrar(livro);
    }
}
