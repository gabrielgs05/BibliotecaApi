using BibliotecaApi.Domain.Entities;
using BibliotecaApi.Domain.Exceptions;
using BibliotecaApi.Infrastructure.Repositories;
using BibliotecaApi.UseCases.Emprestimo.DTO;

namespace BibliotecaApi.UseCases.Emprestimo;

public class CadastrarEmprestimoUC
{
    private readonly EmprestimoRepository _emprestimoRepository = new EmprestimoRepository();
    private readonly LivroRepository _livroRepository = new LivroRepository();
    private readonly UsuarioRepository _usuarioRepository = new UsuarioRepository();

    public async Task<int> Execute(CadastrarEmprestimoInputDTO input)
    {
        // Valida os dados do próprio empréstimo (ids, data prevista futura)
        var emprestimo = new EmprestimoEntity();
        emprestimo.Cadastrar(input.IdUsuario, input.IdLivro, input.DataPrevistaDevolucao);

        if (!await _usuarioRepository.ExisteAsync(input.IdUsuario))
            throw new RegraNegocioException("Usuário não encontrado.");

        if (!await _livroRepository.ExisteAsync(input.IdLivro))
            throw new RegraNegocioException("Livro não encontrado.");

        // Mantém a marcação de atraso do usuário sincronizada com a situação real dos empréstimos
        bool possuiAtraso = await _emprestimoRepository.UsuarioPossuiAtrasoAsync(input.IdUsuario, DateTime.Now);
        await _usuarioRepository.AtualizarPossuiAtrasoAsync(input.IdUsuario, possuiAtraso);

        if (possuiAtraso)
            throw new RegraNegocioException("Usuário com empréstimo em atraso não pode realizar novo empréstimo.");

        if (await _emprestimoRepository.LivroEstaEmprestadoAsync(input.IdLivro))
            throw new RegraNegocioException("Este livro já está emprestado e ainda não foi devolvido.");

        int idEmprestimo = await _emprestimoRepository.Cadastrar(emprestimo);

        // Marca o livro como indisponível
        await _livroRepository.MarcarComoIndisponivel(input.IdLivro);

        return idEmprestimo;
    }
}
