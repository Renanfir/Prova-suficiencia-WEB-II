using System.Net;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes dos servicos de tipos de equipamento (<c>/tipos</c>).
/// </summary>
public sealed class TiposEquipamentoTestes
{
    [Fact]
    public async Task Listar_ComSeedInicial_DeveResponder200ComJsonExato()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("tipos");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        // "audiovisual" fica em minusculas de proposito: e como o enunciado escreve, e
        // o contrato JSON tem que bater 1:1 com o PDF.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "tipos": [
                { "id": 1, "nome": "Computador" },
                { "id": 2, "nome": "audiovisual" },
                { "id": 3, "nome": "Impressora" }
              ]
            }
            """);
    }

    [Fact]
    public async Task Criar_ComNomeNovo_DeveResponder201ComLocation()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "tipos",
            AjudanteJson.Corpo("""{ "nome": "Scanner" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Created);
        await AjudanteJson.DeveTerCorpoAsync(resposta, """{ "id": 4, "nome": "Scanner" }""");

        resposta.Headers.Location.Should().NotBeNull();
        resposta.Headers.Location!.ToString().Should().EndWith("/RestAPIFurb/tipos/4");
    }

    [Fact]
    public async Task Criar_ComNomeExistenteEmCaixaDiferente_DeveResponder409()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        // "Impressora" ja existe no seed; a comparacao ignora maiusculas/minusculas
        // para nao permitir dois tipos que so diferem na caixa.
        using var resposta = await cliente.PostAsync(
            "tipos",
            AjudanteJson.Corpo("""{ "nome": "IMPRESSORA" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 409,
            tituloEsperado: "Conflito com o estado atual do recurso",
            detalheEsperado: "Ja existe um tipo de equipamento chamado 'IMPRESSORA'.");
    }

    [Fact]
    public async Task Criar_SemToken_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "tipos",
            AjudanteJson.Corpo("""{ "nome": "Scanner" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }

    [Fact]
    public async Task Remover_QuandoPossuiEquipamentosVinculados_DeveResponder409()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        // O tipo 1 ("Computador") tem dois equipamentos no seed.
        using var resposta = await cliente.DeleteAsync("tipos/1");

        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 409,
            tituloEsperado: "Conflito com o estado atual do recurso",
            detalheEsperado: FabricaErros.TipoComEquipamentosVinculados().Message);

        // O tipo tem que continuar existindo.
        using var individual = await cliente.GetAsync("tipos/1");

        individual.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Remover_QuandoNaoPossuiVinculos_DeveResponder200()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        // Cria um tipo isolado para ter certeza de que ele nao tem vinculos.
        using var criacao = await cliente.PostAsync(
            "tipos",
            AjudanteJson.Corpo("""{ "nome": "Scanner" }"""));

        criacao.StatusCode.Should().Be(HttpStatusCode.Created);

        using var resposta = await cliente.DeleteAsync("tipos/4");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(resposta, """{ "success": { "text": "tipo removido" } }""");

        MensagemSucessoDto.TextoTipoRemovido.Should().Be("tipo removido");

        using var individual = await cliente.GetAsync("tipos/4");

        individual.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
