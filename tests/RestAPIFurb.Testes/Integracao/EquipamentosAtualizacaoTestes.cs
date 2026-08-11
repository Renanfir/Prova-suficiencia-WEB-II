using System.Net;
using RestAPIFurb.Aplicacao.Equipamento.Validacoes;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes do <c>PUT /equipamentos/{id}</c> (atualizacao <b>parcial</b>).
/// </summary>
public sealed class EquipamentosAtualizacaoTestes
{
    [Fact]
    public async Task Atualizar_InformandoApenasONome_DeveResponder200MantendoOTipo()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "nome": "Notebook Dell G15" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        // O tipo nao foi enviado no corpo, portanto tem que continuar exatamente como
        // estava - inclusive no JSON de resposta, que devolve o recurso completo.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 1, "nome": "Notebook Dell G15", "tipo": { "id": 1, "nome": "Computador" } }""");
    }

    [Fact]
    public async Task Atualizar_InformandoApenasOTipo_DeveResponder200MantendoONome()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "tipo": { "id": 2 } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        // Simetria do caso anterior: o nome ausente permanece intacto e o nome do
        // tipo devolvido e o persistido ("audiovisual", em minusculas como no seed).
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "id": 1, "nome": "Notebook Dell", "tipo": { "id": 2, "nome": "audiovisual" } }""");
    }

    [Fact]
    public async Task Atualizar_ComCorpoVazio_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync("equipamentos/1", AjudanteJson.Corpo("{}"));

        // "{}" e sintaticamente valido, mas semanticamente inutil: nao ha nada para
        // atualizar. Responder 200 aqui esconderia um erro do cliente.
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 400,
            tituloEsperado: "Requisicao invalida",
            detalheEsperado: ValidacoesEquipamento.MensagemPutVazio);
    }

    [Fact]
    public async Task Atualizar_ComNomeNulo_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "nome": null }"""));

        // Aqui esta a diferenca que o Opcional<T> existe para capturar: "nome" ausente
        // manteria o valor atual, mas "nome": null e uma tentativa de remover o
        // atributo, proibida pelo enunciado.
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 400,
            tituloEsperado: "Requisicao invalida",
            detalheEsperado: ValidacoesEquipamento.MensagemRemocaoProibida);
    }

    [Fact]
    public async Task Atualizar_ComTipoNulo_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "tipo": null }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 400,
            tituloEsperado: "Requisicao invalida",
            detalheEsperado: ValidacoesEquipamento.MensagemRemocaoProibida);
    }

    [Fact]
    public async Task Atualizar_ComNomeDeUmCaractere_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "nome": "A" }"""));

        // O nome curto e barrado pelo TamanhoTextoOpcionalAttribute, um atributo de
        // validacao proprio que sabe olhar dentro do Opcional<T>. Por isso o 400 sai
        // no MESMO formato do 400 do POST (ValidationProblemDetails com o dicionario
        // "errors" apontando o campo), e nao em um formato paralelo.
        // A invariante equivalente continua na entidade e na coluna varchar(120):
        // a regra vive nas tres camadas, como exige o requisito 6 do enunciado.
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 400,
            tituloEsperado: "Falha de validacao dos dados enviados");

        problema["errors"].Should().NotBeNull();
        problema["errors"]!.AsObject().ContainsKey("nome").Should().BeTrue(
            "a chave do erro deve ser o campo enviado pelo cliente, sem vazar a propriedade interna 'valor' do Opcional<T>.");
        problema["errors"]!["nome"]!.AsArray()[0]!.GetValue<string>().Should()
                .Be("O nome deve ter entre 2 e 120 caracteres.");
    }

    [Fact]
    public async Task Atualizar_ComTipoIdNegativo_DeveResponder400ComChaveSemVazarOpcional()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "tipo": { "id": -5 } }"""));

        // Regressao: o validador do MVC percorre a struct Opcional<T> e montaria a
        // chave "tipo.valor.id", expondo um detalhe de implementacao no contrato.
        // A normalizacao de chaves descarta o segmento interno "valor".
        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 400);

        var erros = problema["errors"]!.AsObject();
        erros.ContainsKey("tipo.id").Should().BeTrue();
        erros.ContainsKey("tipo.valor.id").Should().BeFalse(
            "a propriedade interna do Opcional<T> nao pode aparecer na chave do erro.");
    }

    [Fact]
    public async Task Atualizar_ComTipoIdInexistente_DeveResponder404()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "tipo": { "id": 999 } }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 404,
            detalheEsperado: "Tipo de equipamento nao encontrado.");
    }

    [Fact]
    public async Task Atualizar_QuandoEquipamentoNaoExiste_DeveResponder404()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.PutAsync(
            "equipamentos/999",
            AjudanteJson.Corpo("""{ "nome": "Notebook Dell G15" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 404,
            detalheEsperado: "Equipamento com id 999 nao encontrado.");
    }

    [Fact]
    public async Task Atualizar_SemToken_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PutAsync(
            "equipamentos/1",
            AjudanteJson.Corpo("""{ "nome": "Notebook Dell G15" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }
}
