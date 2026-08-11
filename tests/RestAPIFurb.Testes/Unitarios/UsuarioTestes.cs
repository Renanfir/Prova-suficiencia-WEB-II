using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes das invariantes da entidade <see cref="Usuario"/>.
/// </summary>
public sealed class UsuarioTestes
{
    private const string HashFicticio = "$2a$11$hash-ficticio-apenas-para-teste";

    [Fact]
    public void Construtor_ComTodosOsDadosValidos_DeveCriarUsuarioNormalizado()
    {
        var usuario = new Usuario("  Renan  ", " renan@furb.br ", " renan ", HashFicticio, PerfisUsuario.Operador);

        usuario.Nome.Should().Be("Renan");
        usuario.Email.Should().Be("renan@furb.br");
        usuario.Login.Should().Be("renan");
        usuario.SenhaHash.Should().Be(HashFicticio);
        usuario.Perfil.Should().Be(PerfisUsuario.Operador);
        usuario.DataCriacao.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void Construtor_ComNomeVazio_DeveLancarRegraDeNegocio()
    {
        var acao = () => new Usuario("  ", "renan@furb.br", "renan", HashFicticio, PerfisUsuario.Operador);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O nome do usuario e obrigatorio.");
    }

    [Fact]
    public void Construtor_ComEmailVazio_DeveLancarRegraDeNegocio()
    {
        var acao = () => new Usuario("Renan", "  ", "renan", HashFicticio, PerfisUsuario.Operador);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O e-mail do usuario e obrigatorio.");
    }

    [Fact]
    public void Construtor_ComLoginVazio_DeveLancarRegraDeNegocio()
    {
        var acao = () => new Usuario("Renan", "renan@furb.br", "  ", HashFicticio, PerfisUsuario.Operador);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O login do usuario e obrigatorio.");
    }

    [Fact]
    public void Construtor_ComHashVazio_DeveLancarRegraDeNegocio()
    {
        var acao = () => new Usuario("Renan", "renan@furb.br", "renan", "  ", PerfisUsuario.Operador);

        // Um usuario sem hash de senha nunca conseguiria autenticar e ainda ocuparia o
        // login: e um estado invalido, nao um usuario "sem senha".
        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O hash da senha e obrigatorio.");
    }

    [Theory]
    [InlineData("renan-furb.br")]
    [InlineData("@furb.br")]
    [InlineData("renan@")]
    [InlineData("renan @furb.br")]
    public void Construtor_ComEmailEmFormatoInvalido_DeveLancarRegraDeNegocio(string email)
    {
        var acao = () => new Usuario("Renan", email, "renan", HashFicticio, PerfisUsuario.Operador);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O e-mail informado nao e valido.");
    }

    [Theory]
    [InlineData("CHEFE")]
    [InlineData("")]
    [InlineData("admin")]
    public void Construtor_ComPerfilInvalido_DeveLancarRegraDeNegocio(string perfil)
    {
        var acao = () => new Usuario("Renan", "renan@furb.br", "renan", HashFicticio, perfil);

        acao.Should().Throw<RegraDeNegocioException>()
            .Which.Message.Should().Be("O perfil deve ser ADMINISTRADOR ou OPERADOR.");
    }

    [Theory]
    [InlineData("administrador", PerfisUsuario.Administrador)]
    [InlineData("  operador  ", PerfisUsuario.Operador)]
    public void Construtor_ComPerfilEmOutraCaixa_DeveNormalizarParaMaiusculas(string informado, string esperado)
    {
        var usuario = new Usuario("Renan", "renan@furb.br", "renan", HashFicticio, informado);

        // A normalizacao e obrigatoria porque a coluna tem check constraint com os
        // valores em maiusculas e [Authorize(Roles = ...)] compara a claim por igualdade.
        usuario.Perfil.Should().Be(esperado);
    }

    [Fact]
    public void EhAdministrador_ComPerfilAdministrador_DeveRetornarVerdadeiro()
    {
        var usuario = new Usuario("Administrador", "admin@furb.br", "admin", HashFicticio, PerfisUsuario.Administrador);

        usuario.EhAdministrador().Should().BeTrue();
    }

    [Fact]
    public void EhAdministrador_ComPerfilOperador_DeveRetornarFalso()
    {
        var usuario = new Usuario("Operador", "operador@furb.br", "operador", HashFicticio, PerfisUsuario.Operador);

        usuario.EhAdministrador().Should().BeFalse();
    }
}
