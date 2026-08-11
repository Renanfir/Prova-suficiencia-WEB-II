using FluentResults;
using Microsoft.AspNetCore.Mvc;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.Comum.Erros;

namespace RestAPIFurb.Api.Comum;

[ApiController]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public abstract class AcoesBase : ControllerBase
{
    // Nao existe [Produces("application/json")] aqui de proposito, e isso e uma
    // pegadinha que custou um bug: ProducesAttribute e um result filter que roda DEPOIS
    // da action e SOBRESCREVE o ContentTypes do ObjectResult. Com ele, a resposta de erro
    // saia como "application/json" em vez de "application/problem+json", quebrando a
    // conformidade com a RFC 7807 que o resto da API promete.
    // O "application/json" das respostas de sucesso continua vindo do formatador JSON
    // configurado no Program, e o Swagger continua documentando os tipos pelos
    // [ProducesResponseType] de cada action.

    protected IActionResult LidarComRetornoGet<T>(Result<T> resultado)
        where T : class => Responder(resultado);

    protected IActionResult LidarComRetornoPut<T>(Result<T> resultado)
        where T : class => Responder(resultado);

    protected IActionResult LidarComRetornoDelete<T>(Result<T> resultado)
        where T : class => Responder(resultado);

    protected IActionResult LidarComRetornoOk<T>(Result<T> resultado)
        where T : class => Responder(resultado);

    protected IActionResult LidarComRetornoPost<T>(Result<T> resultado, string nomeAcaoLeitura)
        where T : EntidadeDtoBase =>
        resultado.IsFailed
            ? LidarComFalha(resultado)
            : CreatedAtAction(nomeAcaoLeitura, new { id = resultado.Value.Id }, resultado.Value);

    protected ActionResult? ValidarIdentificador(int id) =>
        id > 0
            ? null
            : BadRequest(FabricaProblemas.CriarIdentificadorInvalido(HttpContext, id));

    private IActionResult Responder<T>(Result<T> resultado)
        where T : class =>
        resultado.IsFailed
            ? LidarComFalha(resultado)
            : Ok(resultado.Value);

    private IActionResult LidarComFalha(IResultBase resultado)
    {
        var erro = resultado.Errors.FirstOrDefault();

        var (status, titulo) = erro switch
        {
            EntidadeNaoExiste => (StatusCodes.Status404NotFound, "Recurso nao encontrado"),
            Conflito => (StatusCodes.Status409Conflict, "Conflito com o estado atual do recurso"),
            CredenciaisInvalidas => (StatusCodes.Status401Unauthorized, "Nao autenticado"),
            AcaoProibida => (StatusCodes.Status403Forbidden, "Acesso negado"),
            _ => (StatusCodes.Status400BadRequest, "Requisicao invalida"),
        };

        var problema = FabricaProblemas.Criar(
            HttpContext,
            status,
            titulo,
            erro?.Message ?? "A requisicao nao pode ser atendida.");

        return new ObjectResult(problema)
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" },
        };
    }
}
