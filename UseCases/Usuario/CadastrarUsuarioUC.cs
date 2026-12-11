using BibliotecaApi.Domain.Entities;
using BibliotecaApi.Domain.Exceptions;
using BibliotecaApi.Infrastructure.Repositories;
using BibliotecaApi.UseCases.Usuario.DTO;

namespace BibliotecaApi.UseCases.Usuario;

public class CadastrarUsuarioUC
{
    private readonly UsuarioRepository _repository = new UsuarioRepository();

    public async Task<int> Execute(CadastrarUsuarioInputDTO input)
    {
        var usuario = new UsuarioEntity();
        usuario.Cadastrar(input.Nome, input.CPF, input.Email);

        // 1º passo: só consulta. 2º passo: insere (apenas se o CPF não existir).
        if (await _repository.ExisteCpfAsync(usuario.CPF))
            throw new RegraNegocioException("Usuário com este CPF já está cadastrado.");

        return await _repository.Cadastrar(usuario);
    }
}
