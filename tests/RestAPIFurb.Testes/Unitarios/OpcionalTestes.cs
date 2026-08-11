using System.Text.Json;
using RestAPIFurb.Aplicacao.Comum;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes de <see cref="Opcional{T}"/> e do conversor JSON que o acompanha.
/// </summary>
public sealed class OpcionalTestes
{
    private static readonly JsonSerializerOptions Opcoes = AjudanteJson.CriarOpcoes();

    [Fact]
    public void Default_DeveSerNaoInformado()
    {
        var opcional = default(Opcional<string?>);

        // O valor default da struct precisa significar "ausente", sem inicializacao:
        // e essa propriedade que faz o conversor nao precisar de nenhum truque para
        // representar um campo que nao veio no JSON.
        opcional.Definido.Should().BeFalse();
        opcional.Valor.Should().BeNull();
        opcional.ToString().Should().Be("NaoInformado");
    }

    [Fact]
    public void NaoInformado_DeveSerEquivalenteAoDefault()
    {
        Opcional<string?>.NaoInformado.Definido.Should().BeFalse();
    }

    [Fact]
    public void De_ComValor_DeveMarcarComoDefinido()
    {
        var opcional = Opcional<string?>.De("Notebook Dell G15");

        opcional.Definido.Should().BeTrue();
        opcional.Valor.Should().Be("Notebook Dell G15");
        opcional.ToString().Should().Be("Definido(Notebook Dell G15)");
    }

    [Fact]
    public void De_ComNulo_DeveMarcarComoDefinidoComValorNulo()
    {
        var opcional = Opcional<string?>.De(null);

        // "Definido com valor nulo" e justamente o caso proibido pelo enunciado
        // (tentativa de remover atributo): o tipo precisa conseguir representa-lo.
        opcional.Definido.Should().BeTrue();
        opcional.Valor.Should().BeNull();
        opcional.ToString().Should().Be("Definido(null)");
    }

    [Fact]
    public void TentarObter_QuandoDefinido_DeveDevolverVerdadeiroEOValor()
    {
        var opcional = Opcional<string?>.De("Imp HP");

        opcional.TentarObter(out var valor).Should().BeTrue();
        valor.Should().Be("Imp HP");
    }

    [Fact]
    public void TentarObter_QuandoNaoInformado_DeveDevolverFalso()
    {
        var opcional = Opcional<string?>.NaoInformado;

        opcional.TentarObter(out var valor).Should().BeFalse();
        valor.Should().BeNull();
    }

    [Fact]
    public void Desserializar_ComApenasONome_DeveDefinirSomenteONome()
    {
        var dto = JsonSerializer.Deserialize<AtualizarEquipamentoRequisicao>("""{ "nome": "Notebook Dell G15" }""", Opcoes);

        dto.Should().NotBeNull();

        // O conversor so e chamado para propriedades presentes no documento; "tipo"
        // nunca passa por ele e permanece no default (nao informado).
        dto!.Nome.Definido.Should().BeTrue();
        dto.Nome.Valor.Should().Be("Notebook Dell G15");
        dto.Tipo.Definido.Should().BeFalse();
        dto.NenhumCampoInformado.Should().BeFalse();
    }

    [Fact]
    public void Desserializar_ComApenasOTipo_DeveDefinirSomenteOTipo()
    {
        var dto = JsonSerializer.Deserialize<AtualizarEquipamentoRequisicao>("""{ "tipo": { "id": 2 } }""", Opcoes);

        dto.Should().NotBeNull();
        dto!.Tipo.Definido.Should().BeTrue();
        dto.Tipo.Valor.Should().NotBeNull();
        dto.Tipo.Valor!.Id.Should().Be(2);
        dto.Nome.Definido.Should().BeFalse();
    }

    [Fact]
    public void Desserializar_ComCorpoVazio_NaoDeveDefinirNenhumCampo()
    {
        var dto = JsonSerializer.Deserialize<AtualizarEquipamentoRequisicao>("{}", Opcoes);

        dto.Should().NotBeNull();
        dto!.Nome.Definido.Should().BeFalse();
        dto.Tipo.Definido.Should().BeFalse();

        // E esta propriedade calculada que o handler usa para responder 400.
        dto.NenhumCampoInformado.Should().BeTrue();
    }

    [Fact]
    public void Desserializar_ComNomeNulo_DeveDefinirComValorNulo()
    {
        var dto = JsonSerializer.Deserialize<AtualizarEquipamentoRequisicao>("""{ "nome": null }""", Opcoes);

        dto.Should().NotBeNull();
        dto!.Nome.Definido.Should().BeTrue();
        dto.Nome.Valor.Should().BeNull();
        dto.NenhumCampoInformado.Should().BeFalse();
    }

    [Fact]
    public void Desserializar_ComTipoNulo_DeveDefinirComValorNulo()
    {
        var dto = JsonSerializer.Deserialize<AtualizarEquipamentoRequisicao>("""{ "tipo": null }""", Opcoes);

        dto.Should().NotBeNull();
        dto!.Tipo.Definido.Should().BeTrue();
        dto.Tipo.Valor.Should().BeNull();
    }
}
