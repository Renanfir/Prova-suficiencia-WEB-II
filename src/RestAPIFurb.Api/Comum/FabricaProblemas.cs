using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace RestAPIFurb.Api.Comum;

internal static class FabricaProblemas
{
    private static readonly Dictionary<int, string> TiposPorStatus = new()
    {
        [StatusCodes.Status400BadRequest] = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        [StatusCodes.Status401Unauthorized] = "https://tools.ietf.org/html/rfc7235#section-3.1",
        [StatusCodes.Status403Forbidden] = "https://tools.ietf.org/html/rfc7231#section-6.5.3",
        [StatusCodes.Status404NotFound] = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
        [StatusCodes.Status409Conflict] = "https://tools.ietf.org/html/rfc7231#section-6.5.8",
        [StatusCodes.Status500InternalServerError] = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
    };

    private static readonly JsonSerializerOptions OpcoesSerializacao = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static ProblemDetails Criar(HttpContext contexto, int status, string titulo, string detalhe)
    {
        var problema = new ProblemDetails
        {
            Type = ObterTipo(status),
            Title = titulo,
            Status = status,
            Detail = detalhe,

            // PathBase + Path reconstitui a URL completa vista pelo cliente
            // (ex.: /RestAPIFurb/equipamentos/99), ja que UsePathBase remove o
            // prefixo de Request.Path.
            Instance = $"{contexto.Request.PathBase}{contexto.Request.Path}",
        };

        AdicionarRastreio(problema, contexto);

        return problema;
    }

    public static void AdicionarRastreio(ProblemDetails problema, HttpContext contexto)
    {
        problema.Extensions["traceId"] = Activity.Current?.Id ?? contexto.TraceIdentifier;
    }

    public static async Task EscreverAsync(HttpContext contexto, ProblemDetails problema)
    {
        if (contexto.Response.HasStarted)
        {
            // A resposta ja comecou a ser enviada; qualquer tentativa de reescrever
            // o status geraria excecao. Nada a fazer alem de nao piorar a situacao.
            return;
        }

        contexto.Response.Clear();
        contexto.Response.StatusCode = problema.Status ?? StatusCodes.Status500InternalServerError;
        contexto.Response.ContentType = "application/problem+json";

        await contexto.Response.WriteAsync(
            JsonSerializer.Serialize(problema, OpcoesSerializacao),
            contexto.RequestAborted);
    }

    public static string ObterTipo(int status) =>
        TiposPorStatus.TryGetValue(status, out var tipo) ? tipo : "about:blank";

    public static ProblemDetails CriarIdentificadorInvalido(HttpContext contexto, int idRecebido) =>
        Criar(
            contexto,
            StatusCodes.Status400BadRequest,
            "Requisicao invalida",
            $"O identificador deve ser um numero inteiro maior que zero. Valor recebido: {idRecebido}.");
}
