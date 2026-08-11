using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Infraestrutura.Seguranca;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes do servico de hash de senha (BCrypt).
/// </summary>
public sealed class ServicoHashSenhaTestes
{
    private const string SenhaValida = "Furb@2026";

    private readonly IServicoHashSenha _servico = new ServicoHashSenha();

    [Fact]
    public void GerarHash_ComSenhaValida_DeveDevolverHashDiferenteDaSenha()
    {
        var hash = _servico.GerarHash(SenhaValida);

        hash.Should().NotBeNullOrWhiteSpace();
        hash.Should().NotBe(SenhaValida, "guardar a senha em texto puro seria o pior erro possivel.");

        // Formato do BCrypt: $2<versao>$<custo>$<salt+hash>. O custo gravado precisa
        // ser o fator de trabalho configurado.
        hash.Should().StartWith("$2");
        hash.Should().Contain($"${ServicoHashSenha.FatorDeTrabalho}$");
    }

    [Fact]
    public void GerarHash_ChamadoDuasVezesComAMesmaSenha_DeveGerarHashesDiferentes()
    {
        var primeiro = _servico.GerarHash(SenhaValida);
        var segundo = _servico.GerarHash(SenhaValida);

        // Salt aleatorio por chamada: duas pessoas com a mesma senha produzem hashes
        // diferentes, entao vazar a tabela nao revela quem repetiu senha.
        primeiro.Should().NotBe(segundo);
    }

    [Fact]
    public void Verificar_ComSenhaCorreta_DeveRetornarVerdadeiro()
    {
        var hash = _servico.GerarHash(SenhaValida);

        _servico.Verificar(SenhaValida, hash).Should().BeTrue();
    }

    [Fact]
    public void Verificar_ComSenhaIncorreta_DeveRetornarFalso()
    {
        var hash = _servico.GerarHash(SenhaValida);

        _servico.Verificar("Furb@2027", hash).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hash-invalido")]
    [InlineData("$2a$sem-custo-valido")]
    public void Verificar_ComHashVazioOuInvalido_DeveRetornarFalsoSemLancar(string hashArmazenado)
    {
        var acao = () => _servico.Verificar(SenhaValida, hashArmazenado);

        // Um hash corrompido no banco tem que virar 401 (credencial invalida) e nunca
        // um 500: por isso o servico devolve false em vez de propagar a excecao.
        acao.Should().NotThrow();
        _servico.Verificar(SenhaValida, hashArmazenado).Should().BeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Verificar_ComSenhaVaziaOuEmBranco_DeveRetornarFalso(string senha)
    {
        var hash = _servico.GerarHash(SenhaValida);

        _servico.Verificar(senha, hash).Should().BeFalse();
    }

    [Fact]
    public void GerarHash_ComSenhaVazia_DeveLancarArgumentException()
    {
        var acao = () => _servico.GerarHash(string.Empty);

        // Diferente da verificacao, gerar hash de senha vazia e erro de programacao:
        // o DTO ja exige senha, entao chegar aqui vazio indica bug e nao entrada ruim.
        acao.Should().Throw<ArgumentException>();
    }
}
