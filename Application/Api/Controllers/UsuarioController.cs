using BibliotecaApi.UseCases.Usuario;
using BibliotecaApi.UseCases.Usuario.DTO;
using BibliotecaApi.Application.Api.Responses;
using BibliotecaApi.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace BibliotecaApi.Application.Api.Controllers;

[ApiController]
[Authorize]
[Route("[controller]/[action]")]
public class UsuarioController : Controller
{
    private readonly CadastrarUsuarioUC _cadastrarUsuarioUC = new CadastrarUsuarioUC();
    private readonly ILogger<UsuarioController> _logger;

    public UsuarioController(ILogger<UsuarioController> logger)
    {
        _logger = logger;
    }

    [HttpPost]
    [SwaggerOperation(Summary = "Cadastra um novo usuário retornando o seu respectivo Id")]
    [SwaggerResponse(StatusCodes.Status200OK, Type = typeof(ApiResponse<int?>))]
    [SwaggerResponse(StatusCodes.Status400BadRequest)]
    [SwaggerResponse(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cadastrar([FromBody] CadastrarUsuarioInputDTO input)
    {
        try
        {
            int newId = await _cadastrarUsuarioUC.Execute(input);
            return Ok(ApiResponse<int?>.Ok(newId));
        }
        catch (RegraNegocioException ex)
        {
            return BadRequest(ApiResponse<int?>.Falha(ex.Message));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao cadastrar usuário");
            return StatusCode(StatusCodes.Status500InternalServerError, ApiResponse<int?>.Falha("Erro interno ao cadastrar usuário."));
        }
    }
}
