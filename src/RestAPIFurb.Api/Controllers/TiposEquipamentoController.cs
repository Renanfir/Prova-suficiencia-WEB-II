using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Comandos;
using RestAPIFurb.Aplicacao.TipoEquipamento.Consultas;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Requisicoes;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Api.Controllers;

[Route("tipos")]
public sealed class TiposEquipamentoController(IMediator mediador) : AcoesBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ListaTiposEquipamentoDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(CancellationToken cancelamento)
    {
        var resultado = await mediador.Send(new ConsultarTiposEquipamento(), cancelamento);

        return LidarComRetornoGet(resultado);
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TipoEquipamentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(int id, CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        var resultado = await mediador.Send(
            new ConsultarTipoEquipamentoPorId { Id = id },
            cancelamento);

        return LidarComRetornoGet(resultado);
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(TipoEquipamentoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Criar(
        [FromBody] NovoTipoEquipamentoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var resultado = await mediador.Send(
            new ComandoCriarTipoEquipamento { Dados = requisicao },
            cancelamento);

        return LidarComRetornoPost(resultado, nameof(ObterPorId));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = PerfisUsuario.Administrador)]
    [ProducesResponseType(typeof(MensagemSucessoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Remover(int id, CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        var resultado = await mediador.Send(
            new ComandoExcluirTipoEquipamento { Id = id },
            cancelamento);

        return LidarComRetornoDelete(resultado);
    }
}
