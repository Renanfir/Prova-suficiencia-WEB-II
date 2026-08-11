using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes das invariantes da entidade <see cref="TipoEquipamento"/>.
/// </summary>
public sealed class TipoEquipamentoTestes
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("C")]
    public void Construtor_ComNomeInvalido_DeveLancarRegraDeNegocioComoRequisicaoInvalida(string nome)
    {
        var acao = () => new TipoEquipamento(nome);

        var excecao = acao.Should().Throw<RegraDeNegocioException>().Which;

        excecao.EhConflito.Should().BeFalse();
        excecao.Message.Should().Be("O nome do tipo de equipamento deve ter entre 2 e 80 caracteres.");
    }

    [Fact]
    public void Construtor_ComNomeAcimaDoLimite_DeveLancarRegraDeNegocio()
    {
        // 81 caracteres: um acima do varchar(80) declarado no mapeamento.
        var nomeLongo = new string('C', TipoEquipamento.TamanhoMaximoNome + 1);

        var acao = () => new TipoEquipamento(nomeLongo);

        acao.Should().Throw<RegraDeNegocioException>();
    }

    [Fact]
    public void Construtor_ComEspacosNasPontas_DeveAplicarTrim()
    {
        var tipo = new TipoEquipamento("  Impressora  ");

        // Sem o Trim, "Impressora" e " Impressora" seriam dois tipos distintos para o
        // indice unico do banco, mas identicos para o usuario.
        tipo.Nome.Should().Be("Impressora");
    }

    [Fact]
    public void Construtor_ComNomeValido_NaoDeveTerEquipamentosVinculados()
    {
        var tipo = new TipoEquipamento("Computador");

        tipo.Id.Should().Be(0, "o id so e gerado pelo banco no SaveChanges.");
        tipo.Equipamentos.Should().BeEmpty();
        tipo.PossuiEquipamentosVinculados().Should().BeFalse();
    }

    [Fact]
    public void AlterarNome_ComNomeValido_DeveTrocarONome()
    {
        var tipo = new TipoEquipamento("Computador");

        tipo.AlterarNome("Computadores");

        tipo.Nome.Should().Be("Computadores");
    }
}
