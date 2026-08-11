using System.Net;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes dos servicos de <b>leitura</b> de equipamentos (GET), que sao publicos.
/// </summary>
public sealed class EquipamentosLeituraTestes : IClassFixture<FabricaAplicacaoTeste>
{
    /// <summary>Corpo exato da listagem com a carga inicial do enunciado.</summary>
    private const string ListagemDoSeed =
        """
        {
          "equipamentos": [
            { "id": 1, "nome": "Notebook Dell",   "tipo": { "id": 1, "nome": "Computador" } },
            { "id": 2, "nome": "Projetor Epson",  "tipo": { "id": 2, "nome": "audiovisual" } },
            { "id": 3, "nome": "Notebook Lenovo", "tipo": { "id": 1, "nome": "Computador" } }
          ]
        }
        """;

    private readonly FabricaAplicacaoTeste _fabrica;

    /// <summary>Recebe a fabrica compartilhada pela classe.</summary>
    /// <param name="fabrica">Aplicacao em memoria com o banco ja semeado.</param>
    public EquipamentosLeituraTestes(FabricaAplicacaoTeste fabrica)
    {
        _fabrica = fabrica;
    }

    [Fact]
    public async Task Listar_ComSeedInicial_DeveResponder200ComOsTresEquipamentos()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        // Comparacao do documento inteiro: garante o envelope "equipamentos", a ordem
        // por id, o tipo aninhado e - o mais importante - que nenhum campo de
        // auditoria (dataCriacao/dataAtualizacao) vazou da entidade para o contrato.
        await AjudanteJson.DeveTerCorpoAsync(resposta, ListagemDoSeed);
    }

    [Fact]
    public async Task ObterPorId_QuandoExiste_DeveResponder200ComJsonExato()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos/1");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 1, "nome": "Notebook Dell", "tipo": { "id": 1, "nome": "Computador" } }""");
    }

    [Fact]
    public async Task ObterPorId_QuandoNaoExiste_DeveResponder404ComProblemDetails()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos/999");

        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problema = await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: StatusNaoEncontrado,
            tituloEsperado: "Recurso nao encontrado",
            detalheEsperado: "Equipamento com id 999 nao encontrado.");

        // O "instance" precisa reconstruir a URL vista pelo cliente, incluindo o path
        // base que o UsePathBase remove do Request.Path.
        problema["instance"]!.GetValue<string>().Should().Be("/RestAPIFurb/equipamentos/999");
    }

    [Fact]
    public async Task ObterPorId_QuandoIdNaoENumerico_DeveResponder400()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos/abc");

        // 400 e nao 404: "abc" nao e um identificador possivel, portanto o erro esta
        // na requisicao do cliente e nao na inexistencia do recurso.
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: StatusRequisicaoInvalida,
            tituloEsperado: "Requisicao invalida",
            detalheEsperado: "O identificador 'abc' nao e um numero inteiro valido.");
    }

    [Fact]
    public async Task ObterPorId_QuandoIdEZero_DeveResponder400()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos/0");

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: StatusRequisicaoInvalida,
            tituloEsperado: "Requisicao invalida",
            detalheEsperado: "O identificador deve ser um numero inteiro maior que zero. Valor recebido: 0.");
    }

    [Fact]
    public async Task Listar_FiltrandoPorNome_DeveResponder200ComDoisEquipamentos()
    {
        using var cliente = _fabrica.CriarCliente();

        // "notebook" em minusculas: o filtro precisa ignorar a caixa.
        using var resposta = await cliente.GetAsync("equipamentos?nome=notebook");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "equipamentos": [
                { "id": 1, "nome": "Notebook Dell",   "tipo": { "id": 1, "nome": "Computador" } },
                { "id": 3, "nome": "Notebook Lenovo", "tipo": { "id": 1, "nome": "Computador" } }
              ]
            }
            """);
    }

    [Fact]
    public async Task Listar_FiltrandoPorTipoId_DeveResponder200ComUmEquipamento()
    {
        using var cliente = _fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("equipamentos?tipoId=2");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "equipamentos": [
                { "id": 2, "nome": "Projetor Epson", "tipo": { "id": 2, "nome": "audiovisual" } }
              ]
            }
            """);
    }

    /// <summary>Status 400 usado nas assercoes do corpo ProblemDetails.</summary>
    private const int StatusRequisicaoInvalida = 400;

    /// <summary>Status 404 usado nas assercoes do corpo ProblemDetails.</summary>
    private const int StatusNaoEncontrado = 404;
}
