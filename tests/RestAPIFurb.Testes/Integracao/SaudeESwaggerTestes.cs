using System.Net;
using RestAPIFurb.Api.Configuracoes;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes do health check e do documento OpenAPI (requisito 4).
/// </summary>
public sealed class SaudeESwaggerTestes : IClassFixture<FabricaAplicacaoTeste>
{
    /// <summary>Rotas que o documento OpenAPI precisa publicar.</summary>
    private static readonly string[] RotasEsperadas =
    {
        "/equipamentos",
        "/equipamentos/{id}",
        "/tipos",
        "/tipos/{id}",
        "/auth/registrar",
        "/auth/login",
        "/auth/eu",
        "/auth/usuarios/{id}",
        "/saude",
    };

    private readonly FabricaAplicacaoTeste _fabrica;

    /// <summary>Recebe a fabrica compartilhada pela classe.</summary>
    /// <param name="fabrica">Aplicacao em memoria.</param>
    public SaudeESwaggerTestes(FabricaAplicacaoTeste fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Verificar_QuandoAApiEstaNoAr_DeveResponder200ComStatusOk()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("saude");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(resposta, """{ "status": "ok" }""");
    }

    [Fact]
    public async Task Swagger_DeveResponder200ComEsquemaBearerEAsNoveRotas()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync($"swagger/{ConfiguracaoSwagger.NomeDocumento}/swagger.json");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        var documento = await AjudanteJson.LerNoAsync(resposta);

        // Esquema de seguranca: e o que faz o botao Authorize aparecer na UI e o que
        // documenta para o cliente como enviar o token.
        var esquema = documento["components"]!["securitySchemes"]![ConfiguracaoSwagger.EsquemaSeguranca];

        esquema.Should().NotBeNull("o Swagger precisa declarar o esquema de seguranca Bearer.");
        esquema!["type"]!.GetValue<string>().Should().Be("http");
        esquema["scheme"]!.GetValue<string>().Should().Be("bearer");
        esquema["bearerFormat"]!.GetValue<string>().Should().Be("JWT");

        var rotas = documento["paths"]!.AsObject();

        // A rota de apoio para identificador nao numerico usa
        // [ApiExplorerSettings(IgnoreApi = true)] e por isso nao entra na contagem:
        // ela e salvaguarda de contrato, nao um servico publicado.
        rotas.Count.Should().Be(RotasEsperadas.Length);

        foreach (var rota in RotasEsperadas)
        {
            rotas.ContainsKey(rota).Should().BeTrue($"a rota {rota} precisa estar documentada.");
        }
    }
}
