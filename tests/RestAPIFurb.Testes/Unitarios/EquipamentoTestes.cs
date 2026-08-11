using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes das invariantes da entidade <see cref="Equipamento"/>.
/// </summary>
public sealed class EquipamentoTestes
{
    /// <summary>Tipo valido reutilizado pelos cenarios que focam no nome.</summary>
    private static TipoEquipamento CriarTipoValido() => new("Computador");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("A")]
    public void Construtor_ComNomeInvalido_DeveLancarRegraDeNegocioComoRequisicaoInvalida(string nome)
    {
        var acao = () => new Equipamento(nome, CriarTipoValido());

        var excecao = acao.Should().Throw<RegraDeNegocioException>().Which;

        // EhConflito false e o que faz o middleware traduzir para 400 (e nao 409):
        // nome curto e erro de formato da requisicao, nao conflito de estado.
        excecao.EhConflito.Should().BeFalse();
        excecao.Message.Should().Be("O nome do equipamento deve ter entre 2 e 120 caracteres.");
    }

    [Fact]
    public void Construtor_ComNomeAcimaDoLimite_DeveLancarRegraDeNegocio()
    {
        // 121 caracteres: um acima do varchar(120) da coluna. A entidade barra antes
        // de o banco reclamar, o que transforma um erro 500 em um 400 explicavel.
        var nomeLongo = new string('A', Equipamento.TamanhoMaximoNome + 1);

        var acao = () => new Equipamento(nomeLongo, CriarTipoValido());

        acao.Should().Throw<RegraDeNegocioException>().Which.EhConflito.Should().BeFalse();
    }

    [Fact]
    public void Construtor_ComNomeNoLimiteMaximo_DeveAceitar()
    {
        var nomeLimite = new string('A', Equipamento.TamanhoMaximoNome);

        var equipamento = new Equipamento(nomeLimite, CriarTipoValido());

        equipamento.Nome.Should().HaveLength(Equipamento.TamanhoMaximoNome);
    }

    [Fact]
    public void Construtor_ComEspacosNasPontas_DeveAplicarTrim()
    {
        var equipamento = new Equipamento("   Notebook Dell   ", CriarTipoValido());

        // Normalizar no dominio evita dois registros que o usuario ve como iguais
        // ("Notebook Dell" e "Notebook Dell ") escaparem da regra de duplicidade.
        equipamento.Nome.Should().Be("Notebook Dell");
    }

    [Fact]
    public void Construtor_ComTipoNulo_DeveLancarRegraDeNegocio()
    {
        var acao = () => new Equipamento("Notebook Dell", null!);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O tipo do equipamento e obrigatorio.");
    }

    [Fact]
    public void Construtor_DeveGravarDataCriacaoEmUtc()
    {
        var equipamento = new Equipamento("Notebook Dell", CriarTipoValido());

        // A coluna e timestamptz e o Npgsql exige DateTimeKind.Utc; gravar hora local
        // resultaria em excecao no SaveChanges.
        equipamento.DataCriacao.Kind.Should().Be(DateTimeKind.Utc);
        equipamento.DataCriacao.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
        equipamento.DataAtualizacao.Should().BeNull("um registro recem-criado nunca foi atualizado.");
    }

    [Fact]
    public void Construtor_ComTipoValido_DeveVincularOTipoEASuaChave()
    {
        var tipo = CriarTipoValido();

        var equipamento = new Equipamento("Notebook Dell", tipo);

        equipamento.Tipo.Should().BeSameAs(tipo);

        // Tipo novo ainda sem id: a FK e resolvida pelo EF no SaveChanges, pelo grafo
        // de navegacao. Por isso o valor aqui e 0 e nao um lixo qualquer.
        equipamento.TipoEquipamentoId.Should().Be(tipo.Id);
    }

    [Fact]
    public void AlterarNome_ComNomeValido_DeveTrocarONome()
    {
        var equipamento = new Equipamento("Notebook Dell", CriarTipoValido());

        equipamento.AlterarNome("Notebook Dell G15");

        equipamento.Nome.Should().Be("Notebook Dell G15");
    }

    [Fact]
    public void AlterarTipo_ComNulo_DeveLancarRegraDeNegocio()
    {
        var equipamento = new Equipamento("Notebook Dell", CriarTipoValido());

        var acao = () => equipamento.AlterarTipo(null);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O tipo do equipamento e obrigatorio.");
    }

    [Fact]
    public void RegistrarAtualizacao_DevePreencherDataAtualizacaoEmUtc()
    {
        var equipamento = new Equipamento("Notebook Dell", CriarTipoValido());

        equipamento.RegistrarAtualizacao();

        equipamento.DataAtualizacao.Should().NotBeNull();
        equipamento.DataAtualizacao!.Value.Kind.Should().Be(DateTimeKind.Utc);
        equipamento.DataAtualizacao!.Value.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }
}
