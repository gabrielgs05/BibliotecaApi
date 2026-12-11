using BibliotecaApi.Domain.Exceptions;

namespace BibliotecaApi.Domain.Entities;

public sealed class LivroEntity
{
    public int? Id { get; private set; }
    public string Titulo { get; private set; }
    public string Autor { get; private set; }
    public string ISBN { get; private set; }

    public LivroEntity()
    {
    }

    public LivroEntity(int? id, string titulo, string autor, string isbn)
    {
        if (id != null)
        {
            if (id <= 0)
                throw new RegraNegocioException("Id deve ser maior que zero.");
            Id = id.GetValueOrDefault();
        }

        ValidarDados(titulo, autor, isbn);

        Titulo = titulo;
        Autor = autor;
        ISBN = isbn;
    }

    public void Cadastrar(string titulo, string autor, string isbn)
    {
        ValidarDados(titulo, autor, isbn);

        Titulo = titulo;
        Autor = autor;
        ISBN = isbn;
    }

    private static void ValidarDados(string titulo, string autor, string isbn)
    {
        if (string.IsNullOrWhiteSpace(titulo))
            throw new RegraNegocioException("Título não pode ser vazio.");
        if (string.IsNullOrWhiteSpace(autor))
            throw new RegraNegocioException("Autor não pode ser vazio.");
        if (string.IsNullOrWhiteSpace(isbn))
            throw new RegraNegocioException("ISBN não pode ser vazio.");

        // char.IsDigit aceita dígitos Unicode de outros alfabetos; aqui só 0-9 são válidos.
        if (isbn.Length != 13 || isbn.Any(c => c < '0' || c > '9'))
            throw new RegraNegocioException("ISBN deve conter exatamente 13 dígitos numéricos.");
    }
}
