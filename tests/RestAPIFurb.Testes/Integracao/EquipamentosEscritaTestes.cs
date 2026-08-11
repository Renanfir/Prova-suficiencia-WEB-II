using System.Net;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes do <c>POST /equipamentos</c> (criacao).
/// </summary>
public sealed class EquipamentosEscritaTestes
{
    [Fact]
    public async Task Criar_SemToken_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Imp HP", "tipo": { "id": 3, "nome": "Impressora" } }"""));

        // 401 (e nao 403): sem token nao ha identidade para avaliar permissao.
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }

    [Fact]
    public async Task Criar_ComTokenETipoExistente_DeveResponder201ComLocationECorpoExato()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Imp HP", "tipo": { "id": 3, "nome": "Impressora" } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Created);

        // O seed ocupa os ids 1..3, portanto o exemplo do enunciado recebe o id 4.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 4, "nome": "Imp HP", "tipo": { "id": 3, "nome": "Impressora" } }""");

        // 201 sem Location nao e um 201 completo: o cliente precisa saber onde o
        // recurso passou a existir. O Location tem que respeitar o path base.
        resposta.Headers.Location.Should().NotBeNull();
        resposta.Headers.Location!.ToString().Should().EndWith("/RestAPIFurb/equipamentos/4");
    }

    [Fact]
    public async Task Criar_ComNomeVazio_DeveResponder400ComErroNoCampoNome()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "", "tipo": { "id": 3 } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problema = await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 400,
            tituloEsperado: "Falha de validacao dos dados enviados");

        // O dicionario "errors" precisa apontar o campo culpado, em camelCase,
        // para o cliente saber o que corrigir.
        problema["errors"].Should().NotBeNull();
        problema["errors"]!.AsObject().ContainsKey("nome").Should().BeTrue();
    }

    [Fact]
    public async Task Criar_ComTipoIdInexistente_DeveResponder404()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Imp HP", "tipo": { "id": 999 } }"""));

        // Informar um id que nao existe e referenciar um recurso ausente: 404.
        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 404,
            tituloEsperado: "Recurso nao encontrado",
            detalheEsperado: "Tipo de equipamento nao encontrado.");
    }

    [Fact]
    public async Task Criar_ComNomeETipoJaCadastrados_DeveResponder409()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        // "Notebook Dell" no tipo 1 ja existe no seed.
        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Notebook Dell", "tipo": { "id": 1 } }"""));

        // 409 e nao 400: os dados sao validos, o problema e o estado atual do recurso.
        resposta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 409,
            tituloEsperado: "Conflito com o estado atual do recurso",
            detalheEsperado: "Ja existe um equipamento chamado 'Notebook Dell' no tipo 'Computador'.");
    }

    [Fact]
    public async Task Criar_InformandoApenasNomeDeTipoInexistente_DeveResponder201ECriarOTipo()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Scanner Kodak", "tipo": { "nome": "Digitalizacao" } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Created);

        // O tipo novo nasce na mesma transacao do equipamento e recebe o id 4
        // (o seed criou os tipos 1..3).
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 4, "nome": "Scanner Kodak", "tipo": { "id": 4, "nome": "Digitalizacao" } }""");

        // Confirmacao pela porta da frente: o tipo passou a aparecer em GET /tipos.
        using var tipos = await cliente.GetAsync("tipos");

        tipos.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            tipos,
            """
            {
              "tipos": [
                { "id": 1, "nome": "Computador" },
                { "id": 2, "nome": "audiovisual" },
                { "id": 3, "nome": "Impressora" },
                { "id": 4, "nome": "Digitalizacao" }
              ]
            }
            """);
    }

    [Fact]
    public async Task Criar_InformandoNomeDeTipoExistenteEmCaixaDiferente_DeveReaproveitarOMesmoTipo()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Notebook Acer", "tipo": { "nome": "COMPUTADOR" } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Created);

        // "COMPUTADOR" resolve para o tipo 1 ("Computador") e o nome persistido e o
        // que prevalece: a comparacao por nome ignora a caixa justamente para nao
        // criar tipos duplicados so por diferenca de digitacao.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 4, "nome": "Notebook Acer", "tipo": { "id": 1, "nome": "Computador" } }""");

        using var tipos = await cliente.GetAsync("tipos");
        var lista = await AjudanteJson.LerNoAsync(tipos);

        lista["tipos"]!.AsArray().Count.Should().Be(3, "nenhum tipo novo deveria ter sido criado.");
    }

    [Fact]
    public async Task Criar_SemOObjetoTipo_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PostAsync(
            "equipamentos",
            AjudanteJson.Corpo("""{ "nome": "Imp HP" }"""));

        // Sem id e sem nome nao ha como identificar o tipo: a regra combinada esta
        // no IValidatableObject do DTO, entao a falha chega como 400 de validacao.
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problema = await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 400);

        problema["errors"]!.AsObject().ContainsKey("tipo").Should().BeTrue();
    }
}
