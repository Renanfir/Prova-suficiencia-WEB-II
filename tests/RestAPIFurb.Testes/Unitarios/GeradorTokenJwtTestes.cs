using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Infraestrutura.Seguranca;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes do emissor de tokens JWT (<see cref="GeradorTokenJwt"/>) e da validacao das
/// opcoes que ele consome.
/// </summary>
public sealed class GeradorTokenJwtTestes
{
    private const int MinutosExpiracaoTeste = 30;

    /// <summary>Opcoes validas equivalentes as do appsettings, mas isoladas do arquivo.</summary>
    private static OpcoesJwt CriarOpcoesValidas() => new()
    {
        Emissor = "RestAPIFurb.Testes",
        Audiencia = "RestAPIFurb.Testes.Clientes",
        ChaveSecreta = "chave-secreta-de-teste-com-mais-de-32-bytes-0123456789",
        MinutosExpiracao = MinutosExpiracaoTeste,
    };

    private static Usuario CriarAdministrador() =>
        new("Administrador", "admin@furb.br", "admin", "$2a$11$hash-ficticio", PerfisUsuario.Administrador);

    [Fact]
    public void Gerar_ComOpcoesValidas_DeveEmitirTokenComAsClaimsDoUsuario()
    {
        var opcoes = CriarOpcoesValidas();
        var gerador = new GeradorTokenJwt(Options.Create(opcoes));
        var usuario = CriarAdministrador();

        var gerado = gerador.Gerar(usuario);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(gerado.Token);

        // Nomes curtos do padrao JWT (sub, unique_name, email, role): sao os mesmos
        // configurados na validacao com MapInboundClaims = false, o que evita a
        // classica divergencia entre o nome emitido e o nome lido.
        LerClaim(token, ClaimsJwt.Sub).Should().Be(usuario.Id.ToString(CultureInfo.InvariantCulture));
        LerClaim(token, ClaimsJwt.NomeUnico).Should().Be(usuario.Login);
        LerClaim(token, ClaimsJwt.Email).Should().Be(usuario.Email);
        LerClaim(token, ClaimsJwt.Perfil).Should().Be(usuario.Perfil);
        LerClaim(token, ClaimsJwt.IdentificadorToken).Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Gerar_ComOpcoesValidas_NaoDeveIncluirSenhaNemHashNoPayload()
    {
        var gerador = new GeradorTokenJwt(Options.Create(CriarOpcoesValidas()));

        var gerado = gerador.Gerar(CriarAdministrador());

        var token = new JwtSecurityTokenHandler().ReadJwtToken(gerado.Token);

        // Qualquer pessoa com o token consegue ler o payload: colocar o hash ali
        // seria vazar a credencial.
        token.Claims.Should().NotContain(claim => claim.Value.Contains("hash", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Gerar_ComOpcoesValidas_DeveDefinirEmissorAudienciaEExpiracao()
    {
        var opcoes = CriarOpcoesValidas();
        var gerador = new GeradorTokenJwt(Options.Create(opcoes));

        var gerado = gerador.Gerar(CriarAdministrador());

        var token = new JwtSecurityTokenHandler().ReadJwtToken(gerado.Token);

        token.Issuer.Should().Be(opcoes.Emissor);
        token.Audiences.Should().Contain(opcoes.Audiencia);

        // A expiracao anunciada no corpo da resposta de login tem que ser a mesma que
        // esta assinada dentro do token (o "exp" tem precisao de segundos).
        token.ValidTo.Should().BeCloseTo(gerado.ExpiraEmUtc, TimeSpan.FromSeconds(2));
        gerado.ExpiraEmUtc.Should().BeCloseTo(
            DateTime.UtcNow.AddMinutes(MinutosExpiracaoTeste),
            TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Gerar_ChamadoDuasVezes_DeveProduzirIdentificadoresDeTokenDiferentes()
    {
        var gerador = new GeradorTokenJwt(Options.Create(CriarOpcoesValidas()));
        var usuario = CriarAdministrador();

        var primeiro = new JwtSecurityTokenHandler().ReadJwtToken(gerador.Gerar(usuario).Token);
        var segundo = new JwtSecurityTokenHandler().ReadJwtToken(gerador.Gerar(usuario).Token);

        // O jti da identidade unica a cada emissao, o que viabilizaria uma futura
        // lista de revogacao sem mudar o formato do token.
        LerClaim(primeiro, ClaimsJwt.IdentificadorToken)
            .Should().NotBe(LerClaim(segundo, ClaimsJwt.IdentificadorToken));
    }

    [Fact]
    public void Gerar_ComUsuarioNulo_DeveLancarArgumentNullException()
    {
        var gerador = new GeradorTokenJwt(Options.Create(CriarOpcoesValidas()));

        var acao = () => gerador.Gerar(null!);

        acao.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Construtor_ComChaveMenorQueOMinimo_DeveLancarInvalidOperationException()
    {
        var opcoes = CriarOpcoesValidas();
        opcoes.ChaveSecreta = "chave-curta";

        var acao = () => new GeradorTokenJwt(Options.Create(opcoes));

        // Falhar na construcao (e nao no primeiro login) e deliberado: HMAC-SHA256
        // exige ao menos 32 bytes e o erro precisa aparecer na inicializacao.
        acao.Should().Throw<InvalidOperationException>()
            .WithMessage($"*{OpcoesJwt.TamanhoMinimoChaveEmBytes} bytes*");
    }

    [Fact]
    public void Validar_ComEmissorVazio_DeveLancarInvalidOperationException()
    {
        var opcoes = CriarOpcoesValidas();
        opcoes.Emissor = string.Empty;

        var acao = opcoes.Validar;

        acao.Should().Throw<InvalidOperationException>()
            .WithMessage("*Jwt:Emissor*");
    }

    [Fact]
    public void Validar_ComAudienciaVazia_DeveLancarInvalidOperationException()
    {
        var opcoes = CriarOpcoesValidas();
        opcoes.Audiencia = string.Empty;

        var acao = opcoes.Validar;

        acao.Should().Throw<InvalidOperationException>()
            .WithMessage("*Jwt:Audiencia*");
    }

    [Fact]
    public void Validar_ComMinutosDeExpiracaoInvalidos_DeveLancarInvalidOperationException()
    {
        var opcoes = CriarOpcoesValidas();
        opcoes.MinutosExpiracao = 0;

        var acao = opcoes.Validar;

        acao.Should().Throw<InvalidOperationException>()
            .WithMessage("*Jwt:MinutosExpiracao*");
    }

    /// <summary>Le o valor de uma claim do token, falhando o teste se ela nao existir.</summary>
    /// <param name="token">Token ja decodificado.</param>
    /// <param name="nome">Nome da claim.</param>
    private static string LerClaim(JwtSecurityToken token, string nome)
    {
        var claim = token.Claims.FirstOrDefault(item => item.Type == nome);

        claim.Should().NotBeNull($"o token precisa trazer a claim '{nome}'.");

        return claim!.Value;
    }
}
