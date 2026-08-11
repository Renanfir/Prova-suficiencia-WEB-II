using System.Net;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes do <c>DELETE /equipamentos/{id}</c>.
/// </summary>
public sealed class EquipamentosRemocaoTestes
{
    [Fact]
    public async Task Remover_ComPerfilAdministrador_DeveResponder200ERetirarDaListagem()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.DeleteAsync("equipamentos/3");

        // 200 (e nao 204) porque o enunciado especifica um corpo de resposta, e por
        // definicao 204 No Content nao pode ter corpo.
        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """{ "success": { "text": "equipamento removido" } }""");

        // O texto literal acima e o do enunciado; a constante da aplicacao confirma
        // que o codigo de producao usa exatamente a mesma frase.
        MensagemSucessoDto.TextoEquipamentoRemovido.Should().Be("equipamento removido");

        // A remocao precisa ser real: a listagem tem que passar a devolver 2 itens.
        using var listagem = await cliente.GetAsync("equipamentos");

        listagem.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            listagem,
            """
            {
              "equipamentos": [
                { "id": 1, "nome": "Notebook Dell",  "tipo": { "id": 1, "nome": "Computador" } },
                { "id": 2, "nome": "Projetor Epson", "tipo": { "id": 2, "nome": "audiovisual" } }
              ]
            }
            """);

        // E o recurso individual passa a responder 404.
        using var individual = await cliente.GetAsync("equipamentos/3");

        individual.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Remover_ComPerfilOperador_DeveResponder403()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoOperadorAsync();

        using var resposta = await cliente.DeleteAsync("equipamentos/3");

        // O token e valido (autenticado), mas o perfil nao autoriza a operacao.
        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 403,
            tituloEsperado: "Acesso negado");

        // Nada pode ter sido removido.
        using var individual = await cliente.GetAsync("equipamentos/3");

        individual.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Remover_SemToken_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.DeleteAsync("equipamentos/3");

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }

    [Fact]
    public async Task Remover_QuandoNaoExiste_DeveResponder404()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.DeleteAsync("equipamentos/999");

        resposta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 404,
            detalheEsperado: "Equipamento com id 999 nao encontrado.");
    }
}
