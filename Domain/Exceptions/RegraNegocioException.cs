namespace BibliotecaApi.Domain.Exceptions;

// Violação de uma regra de negócio.

public class RegraNegocioException : Exception
{
    public RegraNegocioException(string mensagem) : base(mensagem) { }
}
