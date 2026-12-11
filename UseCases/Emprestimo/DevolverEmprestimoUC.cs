using BibliotecaApi.Domain.Exceptions;
using BibliotecaApi.Infrastructure.Repositories;
using BibliotecaApi.UseCases.Emprestimo.DTO;

namespace BibliotecaApi.UseCases.Emprestimo;

public class DevolverEmprestimoUC
{
    private readonly EmprestimoRepository _emprestimoRepository = new EmprestimoRepository();
    private readonly LivroRepository _livroRepository = new LivroRepository();
    private readonly UsuarioRepository _usuarioRepository = new UsuarioRepository();

    public async Task<string> Execute(DevolverEmprestimoInputDTO input)
    {
        var emprestimo = await _emprestimoRepository.ObterPorIdAsync(input.IdEmprestimo);

        if (emprestimo == null)
            throw new RegraNegocioException("Empréstimo não encontrado.");

        if (emprestimo.DataDevolucao != null)
            throw new RegraNegocioException("Este empréstimo já foi devolvido.");

        emprestimo.RegistrarDevolucao(DateTime.Now);

        // Apenas atualiza o registro existente (antes também inseria uma linha duplicada).
        await _emprestimoRepository.Atualizar(emprestimo);

        await _livroRepository.MarcarComoDisponivel(emprestimo.IdLivro);

        // A devolução pode ter regularizado o último atraso do usuário
        bool possuiAtraso = await _emprestimoRepository.UsuarioPossuiAtrasoAsync(emprestimo.IdUsuario, DateTime.Now);
        await _usuarioRepository.AtualizarPossuiAtrasoAsync(emprestimo.IdUsuario, possuiAtraso);

        return $"Empréstimo devolvido com sucesso. Multa: R${emprestimo.Multa:F2}, Total a pagar: R${emprestimo.Total:F2}";
    }
}
