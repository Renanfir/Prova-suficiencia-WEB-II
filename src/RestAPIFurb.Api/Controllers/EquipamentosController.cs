using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Api.Filtros;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Comandos;
using RestAPIFurb.Aplicacao.Equipamento.Consultas;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Api.Controllers;

[Route("equipamentos")]
public sealed class EquipamentosController(IMediator mediador) : AcoesBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ListaEquipamentosDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> Listar(
        [FromQuery] FiltroEquipamento filtro,
        CancellationToken cancelamento)
    {
        var consulta = new ConsultarEquipamentosPorFiltro
        {
            Nome = filtro.Nome,
            TipoId = filtro.TipoId,
        };

        return LidarComRetornoGet(await mediador.Send(consulta, cancelamento));
    }

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(EquipamentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterPorId(int id, CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        return LidarComRetornoGet(
            await mediador.Send(new ConsultarEquipamentoPorId { Id = id }, cancelamento));
    }

    [HttpPost]
    [Authorize]
    [ProducesResponseType(typeof(EquipamentoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    // Sem 404: o tipo informado por id inexistente nao interrompe mais o cadastro -
    // ele e criado a partir do nome (ValidacoesEquipamento.ResolverTipoAsync).
    public async Task<IActionResult> Criar(
        [FromBody] CriarEquipamentoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var comando = new ComandoCriarEquipamento { Dados = requisicao };

        // O nome da action de leitura e o que o CreatedAtAction usa para montar o
        // header Location, respeitando o path base (/RestAPIFurb).
        return LidarComRetornoPost(await mediador.Send(comando, cancelamento), nameof(ObterPorId));
    }

    [HttpPut("{id:int}")]
    [Authorize]
    [ProducesResponseType(typeof(EquipamentoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Atualizar(
        int id,
        [FromBody] AtualizarEquipamentoRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        var comando = new ComandoAtualizarEquipamento { Id = id, Dados = requisicao };

        return LidarComRetornoPut(await mediador.Send(comando, cancelamento));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = PerfisUsuario.Administrador)]
    [ProducesResponseType(typeof(MensagemSucessoDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Remover(int id, CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        return LidarComRetornoDelete(
            await mediador.Send(new ComandoExcluirEquipamento { Id = id }, cancelamento));
    }

    [HttpGet("{id}")]
    [HttpPut("{id}")]
    [HttpDelete("{id}")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public ActionResult IdentificadorNaoNumerico(string id) =>
        BadRequest(FabricaProblemas.Criar(
            HttpContext,
            StatusCodes.Status400BadRequest,
            "Requisicao invalida",
            $"O identificador '{id}' nao e um numero inteiro valido."));
}
