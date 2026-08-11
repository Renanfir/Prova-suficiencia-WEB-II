using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using RestAPIFurb.Api.Comum;

namespace RestAPIFurb.Api.Configuracoes;

public static class ConfiguracaoValidacaoModelo
{
    public static IServiceCollection AdicionarRespostaDeValidacaoPadronizada(this IServiceCollection servicos)
    {
        servicos.Configure<ApiBehaviorOptions>(opcoes =>
        {
            opcoes.InvalidModelStateResponseFactory = contextoAcao =>
            {
                var erros = AgruparErros(contextoAcao.ModelState);

                var problema = new ValidationProblemDetails(erros)
                {
                    Type = FabricaProblemas.ObterTipo(StatusCodes.Status400BadRequest),
                    Title = "Falha de validacao dos dados enviados",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "Um ou mais campos nao passaram na validacao. Consulte a propriedade 'errors'.",
                    Instance = $"{contextoAcao.HttpContext.Request.PathBase}{contextoAcao.HttpContext.Request.Path}",
                };

                FabricaProblemas.AdicionarRastreio(problema, contextoAcao.HttpContext);

                return new BadRequestObjectResult(problema)
                {
                    ContentTypes = { "application/problem+json" },
                };
            };
        });

        return servicos;
    }

    private static Dictionary<string, string[]> AgruparErros(
        Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary estadoModelo)
    {
        var erros = new Dictionary<string, string[]>(StringComparer.Ordinal);

        foreach (var entrada in estadoModelo)
        {
            var estadoCampo = entrada.Value;

            if (estadoCampo is null || estadoCampo.Errors.Count == 0)
            {
                continue;
            }

            var chave = NormalizarChave(entrada.Key);

            var mensagens = estadoCampo.Errors
                                   .Select(erro => string.IsNullOrWhiteSpace(erro.ErrorMessage)
                                       ? "O valor informado nao e valido."
                                       : erro.ErrorMessage)
                                   .ToArray();

            // Chaves diferentes podem colapsar na mesma chave normalizada
            // (ex.: "$.nome" e "Nome"). Nesse caso as mensagens sao concatenadas em
            // vez de uma sobrescrever a outra.
            erros[chave] = erros.TryGetValue(chave, out var existentes)
                ? existentes.Concat(mensagens).Distinct(StringComparer.Ordinal).ToArray()
                : mensagens;
        }

        return erros;
    }

    private const string SegmentoInternoOpcional = "Valor";

    private static string NormalizarChave(string chave)
    {
        if (string.IsNullOrEmpty(chave))
        {
            // Erro sem campo associado (ex.: JSON malformado na raiz do documento).
            return "$";
        }

        var semPrefixo = chave.StartsWith("$.", StringComparison.Ordinal)
            ? chave[2..]
            : chave;

        var segmentos = semPrefixo
                        .Split('.', StringSplitOptions.RemoveEmptyEntries)
                        .Where(segmento => !string.Equals(
                            segmento,
                            SegmentoInternoOpcional,
                            StringComparison.OrdinalIgnoreCase))
                        .ToArray();

        return segmentos.Length == 0
            ? semPrefixo
            : string.Join('.', segmentos.Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
