using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Api.Middlewares;

public sealed class MiddlewareTratamentoExcecoes
{
    private readonly RequestDelegate _proximo;
    private readonly ILogger<MiddlewareTratamentoExcecoes> _registrador;
    private readonly IHostEnvironment _ambiente;

    public MiddlewareTratamentoExcecoes(
        RequestDelegate proximo,
        ILogger<MiddlewareTratamentoExcecoes> registrador,
        IHostEnvironment ambiente)
    {
        _proximo = proximo;
        _registrador = registrador;
        _ambiente = ambiente;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _proximo(contexto);
        }
        catch (OperationCanceledException) when (contexto.RequestAborted.IsCancellationRequested)
        {
            // O cliente desistiu da requisicao. Nao e erro do servidor: nao ha nada
            // para responder e nao faz sentido registrar como falha.
            _registrador.LogInformation("Requisicao {Metodo} {Caminho} cancelada pelo cliente.",
                contexto.Request.Method,
                contexto.Request.Path);
        }
        catch (Exception excecao)
        {
            await TratarAsync(contexto, excecao);
        }
    }

    private async Task TratarAsync(HttpContext contexto, Exception excecao)
    {
        var problema = MontarProblema(contexto, excecao);

        if (problema.Status >= StatusCodes.Status500InternalServerError)
        {
            _registrador.LogError(excecao, "Falha nao prevista em {Metodo} {Caminho}.",
                contexto.Request.Method,
                contexto.Request.Path);
        }
        else
        {
            // Erros esperados (404, 409, 400...) sao parte do contrato da API:
            // registrados como aviso, sem stack trace poluindo o log.
            _registrador.LogWarning("{Status} em {Metodo} {Caminho}: {Detalhe}",
                problema.Status,
                contexto.Request.Method,
                contexto.Request.Path,
                problema.Detail);
        }

        await FabricaProblemas.EscreverAsync(contexto, problema);
    }

    private ProblemDetails MontarProblema(HttpContext contexto, Exception excecao) => excecao switch
    {
        RecursoNaoEncontradoException naoEncontrado => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status404NotFound,
            "Recurso nao encontrado",
            naoEncontrado.Message),

        RegraDeNegocioException regra when regra.EhConflito => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status409Conflict,
            "Conflito com o estado atual do recurso",
            regra.Message),

        RegraDeNegocioException regra => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status400BadRequest,
            "Requisicao invalida",
            regra.Message),

        CredenciaisInvalidasException credenciais => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status401Unauthorized,
            "Nao autenticado",
            credenciais.Message),

        // Rede de seguranca: se duas requisicoes simultaneas passarem pela
        // verificacao previa, o indice unico (ou a FK) barra a segunda e o erro
        // chega aqui como DbUpdateException. Conflito de estado -> 409.
        DbUpdateException atualizacao => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status409Conflict,
            "Conflito de integridade no banco de dados",
            _ambiente.IsDevelopment()
                ? atualizacao.InnerException?.Message ?? atualizacao.Message
                : "A operacao viola uma restricao de integridade do banco de dados."),

        _ => FabricaProblemas.Criar(
            contexto,
            StatusCodes.Status500InternalServerError,
            "Erro interno do servidor",

            // Em producao a mensagem e generica: detalhes internos e stack trace
            // nunca devem vazar para o cliente.
            _ambiente.IsDevelopment()
                ? excecao.ToString()
                : "Ocorreu um erro inesperado ao processar a requisicao."),
    };
}
