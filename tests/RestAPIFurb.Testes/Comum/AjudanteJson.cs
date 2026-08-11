using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RestAPIFurb.Aplicacao.Comum;

namespace RestAPIFurb.Testes.Comum;

/// <summary>
/// Utilitarios de JSON usados pelos testes de integracao.
/// </summary>
public static class AjudanteJson
{
    /// <summary>Content type das requisicoes enviadas nos testes.</summary>
    public const string TipoConteudo = "application/json";

    private static readonly JsonSerializerOptions OpcoesLeitura = CriarOpcoes();

    /// <summary>
    /// Cria as mesmas opcoes de serializacao que o <c>Program</c> registra no MVC.
    /// </summary>
    public static JsonSerializerOptions CriarOpcoes()
    {
        var opcoes = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };

        opcoes.Converters.Add(new OpcionalJsonConverterFactory());

        return opcoes;
    }

    /// <summary>Monta o corpo de uma requisicao a partir de um JSON literal.</summary>
    /// <param name="json">Documento JSON exatamente como o cliente enviaria.</param>
    public static StringContent Corpo(string json) => new(json, Encoding.UTF8, TipoConteudo);

    /// <summary>Le o corpo da resposta como texto.</summary>
    /// <param name="resposta">Resposta HTTP recebida.</param>
    public static async Task<string> LerTextoAsync(HttpResponseMessage resposta)
    {
        ArgumentNullException.ThrowIfNull(resposta);

        return await resposta.Content.ReadAsStringAsync();
    }

    /// <summary>Le o corpo da resposta como arvore JSON navegavel.</summary>
    /// <param name="resposta">Resposta HTTP recebida.</param>
    public static async Task<JsonNode> LerNoAsync(HttpResponseMessage resposta)
    {
        var texto = await LerTextoAsync(resposta);
        var no = JsonNode.Parse(texto);

        no.Should().NotBeNull($"a resposta deveria trazer um documento JSON, mas veio: '{texto}'.");

        return no!;
    }

    /// <summary>Le o corpo da resposta desserializando para um tipo concreto.</summary>
    /// <typeparam name="T">Tipo de destino (DTO de resposta da aplicacao).</typeparam>
    /// <param name="resposta">Resposta HTTP recebida.</param>
    public static async Task<T> LerComoAsync<T>(HttpResponseMessage resposta)
        where T : class
    {
        var texto = await LerTextoAsync(resposta);
        var valor = JsonSerializer.Deserialize<T>(texto, OpcoesLeitura);

        valor.Should().NotBeNull($"a resposta deveria ser desserializavel em {typeof(T).Name}, mas veio: '{texto}'.");

        return valor!;
    }

    /// <summary>
    /// Devolve a forma canonica de um JSON: propriedades de objetos ordenadas por
    /// nome, sem espacos e sem indentacao.
    /// </summary>
    /// <param name="json">Documento JSON de origem.</param>
    public static string Canonizar(string json) =>
        Normalizar(JsonNode.Parse(json))?.ToJsonString() ?? "null";

    /// <summary>
    /// Verifica que o corpo da resposta e <b>exatamente</b> o JSON esperado (nem um
    /// campo a mais, nem um a menos).
    /// </summary>
    /// <param name="resposta">Resposta HTTP recebida.</param>
    /// <param name="jsonEsperado">Documento JSON esperado, como no enunciado.</param>
    public static async Task DeveTerCorpoAsync(HttpResponseMessage resposta, string jsonEsperado)
    {
        var texto = await LerTextoAsync(resposta);

        Canonizar(texto).Should().Be(
            Canonizar(jsonEsperado),
            $"o corpo devolvido foi: {texto}");
    }

    /// <summary>
    /// Verifica que o corpo segue o formato ProblemDetails (RFC 7807) com o status, o
    /// titulo e o detalhe esperados, e que traz o identificador de rastreio.
    /// </summary>
    /// <param name="resposta">Resposta HTTP recebida.</param>
    /// <param name="statusEsperado">Status que deve constar no proprio corpo.</param>
    /// <param name="tituloEsperado">Titulo esperado, ou nulo para nao verificar.</param>
    /// <param name="detalheEsperado">Detalhe esperado, ou nulo para nao verificar.</param>
    public static async Task<JsonNode> DeveSerProblemaAsync(
        HttpResponseMessage resposta,
        int statusEsperado,
        string? tituloEsperado = null,
        string? detalheEsperado = null)
    {
        var problema = await LerNoAsync(resposta);

        problema["status"]!.GetValue<int>().Should().Be(statusEsperado);

        // traceId e o que permite cruzar o erro visto pelo cliente com a linha
        // correspondente no log do servidor: se ele desaparecer, o contrato de erro
        // da API perdeu uma garantia.
        problema["traceId"].Should().NotBeNull("todo erro da API deve trazer traceId.");
        problema["traceId"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();

        if (tituloEsperado is not null)
        {
            problema["title"]!.GetValue<string>().Should().Be(tituloEsperado);
        }

        if (detalheEsperado is not null)
        {
            problema["detail"]!.GetValue<string>().Should().Be(detalheEsperado);
        }

        return problema;
    }

    /// <summary>
    /// Reconstroi a arvore JSON com as propriedades de cada objeto em ordem
    /// alfabetica, tornando a serializacao independente da ordem de escrita.
    /// </summary>
    /// <param name="no">No de origem.</param>
    private static JsonNode? Normalizar(JsonNode? no)
    {
        if (no is JsonObject objeto)
        {
            var ordenado = new JsonObject();

            foreach (var propriedade in objeto.OrderBy(par => par.Key, StringComparer.Ordinal))
            {
                ordenado[propriedade.Key] = Normalizar(propriedade.Value?.DeepClone());
            }

            return ordenado;
        }

        if (no is JsonArray lista)
        {
            var copia = new JsonArray();

            foreach (var item in lista)
            {
                copia.Add(Normalizar(item?.DeepClone()));
            }

            return copia;
        }

        return no?.DeepClone();
    }
}
