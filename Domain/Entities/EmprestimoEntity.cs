using BibliotecaApi.Domain.Exceptions;

namespace BibliotecaApi.Domain.Entities;

public class EmprestimoEntity
{
    // Regra de multa: R$ 2,00/dia nos 3 primeiros dias de atraso, R$ 3,50/dia do 4º dia em diante, máximo R$ 50,00
    private const int DiasComMultaInicial = 3;
    private const decimal MultaDiariaInicial = 2.00m;
    private const decimal MultaDiariaAposInicial = 3.50m;
    private const decimal MultaMaxima = 50.00m;

    public int Id { get; set; }
    public int IdUsuario { get; private set; }
    public int IdLivro { get; private set; }
    public DateTime DataEmprestimo { get; private set; }
    public DateTime DataPrevistaDevolucao { get; private set; }
    public DateTime? DataDevolucao { get; private set; }
    public Decimal Valor { get; private set; }
    public Decimal Multa { get; private set; }
    public Decimal Total { get; private set; }

    public void Cadastrar(int idUsuario, int idLivro, DateTime dataPrevista)
    {
        if (idUsuario <= 0)
            throw new RegraNegocioException("Usuário inválido.");

        if (idLivro <= 0)
            throw new RegraNegocioException("Livro inválido.");

        if (dataPrevista <= DateTime.Now)
            throw new RegraNegocioException("A data prevista de devolução deve ser futura.");

        IdUsuario = idUsuario;
        IdLivro = idLivro;
        DataEmprestimo = DateTime.Now;
        DataPrevistaDevolucao = dataPrevista;
        DataDevolucao = null;
        Valor = 5.00m;
    }

    public void RegistrarDevolucao(DateTime dataDevolucao)
    {
        DataDevolucao = dataDevolucao;
        Multa = CalcularMulta();
        Total = Valor + Multa;
    }

    private decimal CalcularMulta()
    {
        if (DataDevolucao == null)
            throw new RegraNegocioException("Empréstimo ainda não devolvido.");

        // Devolução no prazo (ou antes): sem multa.
        if (DataDevolucao.Value <= DataPrevistaDevolucao)
            return 0m;

        int diasAtraso = (DataDevolucao.Value - DataPrevistaDevolucao).Days;

        int diasMultaInicial = Math.Min(diasAtraso, DiasComMultaInicial);        // ex.: 5 dias de atraso -> 3
        int diasAposInicial = Math.Max(diasAtraso - DiasComMultaInicial, 0);     // ex.: 5 dias de atraso -> 2

        decimal multa = diasMultaInicial * MultaDiariaInicial
                      + diasAposInicial * MultaDiariaAposInicial;                // ex.: 3*2,00 + 2*3,50 = 13,00

        return Math.Min(multa, MultaMaxima);
    }
}
