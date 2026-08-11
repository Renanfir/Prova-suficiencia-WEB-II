using System.Security.Claims;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Aplicacao.Usuario.Comandos;
using RestAPIFurb.Aplicacao.Usuario.Consultas;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Aplicacao.Usuario.Requisicoes;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Api.Controllers;

[Route("auth")]
public sealed class AutenticacaoController(IMediator mediador) : AcoesBase
{
    [HttpPost("registrar")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(
        [FromBody] RegistrarUsuarioRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var resultado = await mediador.Send(
            new ComandoRegistrarUsuario { Dados = requisicao },
            cancelamento);

        // O nome da action de leitura e o que faz o Location sair como
        // /RestAPIFurb/auth/usuarios/{id}.
        return LidarComRetornoPost(resultado, nameof(ObterUsuarioPorId));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Autenticar(
        [FromBody] AutenticarUsuarioRequisicao requisicao,
        CancellationToken cancelamento)
    {
        var resultado = await mediador.Send(
            new ComandoAutenticarUsuario { Dados = requisicao },
            cancelamento);

        return LidarComRetornoOk(resultado);
    }

    [HttpGet("eu")]
    [Authorize]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eu(CancellationToken cancelamento)
    {
        // A claim e lida aqui, e nao no handler: quem sabe o que e um HttpContext e a
        // camada de API. O handler recebe apenas um identificador.
        var identificador = User.FindFirstValue(ClaimsJwt.Sub);

        if (!int.TryParse(identificador, out var usuarioId) || usuarioId <= 0)
        {
            // Token assinado, mas sem a claim "sub" utilizavel: nao da para saber
            // quem esta chamando, portanto 401.
            return Unauthorized(FabricaProblemas.Criar(
                HttpContext,
                StatusCodes.Status401Unauthorized,
                "Nao autenticado",
                "O token nao possui a claim 'sub' com um identificador valido."));
        }

        var resultado = await mediador.Send(
            new ConsultarUsuarioPorId { Id = usuarioId },
            cancelamento);

        return LidarComRetornoGet(resultado);
    }

    [HttpGet("usuarios/{id:int}")]
    [Authorize(Roles = PerfisUsuario.Administrador)]
    [ProducesResponseType(typeof(UsuarioDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterUsuarioPorId(
        int id,
        CancellationToken cancelamento)
    {
        var identificadorInvalido = ValidarIdentificador(id);

        if (identificadorInvalido is not null)
        {
            return identificadorInvalido;
        }

        var resultado = await mediador.Send(
            new ConsultarUsuarioPorId { Id = id },
            cancelamento);

        return LidarComRetornoGet(resultado);
    }
}
