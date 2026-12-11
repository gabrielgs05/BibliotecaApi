using System.Text.Json.Serialization;

namespace BibliotecaApi.Application.Api.Responses;

public class ApiResponse<T>
{
    [JsonPropertyName("sucesso")]
    public bool Sucesso { get; set; }

    [JsonPropertyName("conteudo")]
    public T? Conteudo { get; set; }

    [JsonPropertyName("mensagem_erro")]
    public string? MensagemErro { get; set; }

    public static ApiResponse<T> Ok(T conteudo) => new() { Sucesso = true, Conteudo = conteudo };
    public static ApiResponse<T> Falha(string erro) => new() { Sucesso = false, MensagemErro = erro };
}
