using System.Net;
using RestAPIFurb.Api.Inicializacao;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Integracao;

/// <summary>
/// Testes de cadastro e autenticacao de usuarios (<c>/auth</c>) - requisito 3.
/// </summary>
public sealed class AutenticacaoTestes
{
    /// <summary>Corpo de cadastro valido, igual ao exemplo do enunciado.</summary>
    private const string CorpoRegistroValido =
        """
        {
          "nome": "Renan",
          "email": "renan@furb.br",
          "login": "renan",
          "senha": "Furb@2026",
          "perfil": "ADMINISTRADOR"
        }
        """;

    [Fact]
    public async Task Autenticar_ComCredenciaisCorretas_DeveResponder200ComToken()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "auth/login",
            AjudanteJson.Corpo($"{{\"login\":\"admin\",\"senha\":\"{InicializadorBancoDados.SenhaPadraoSeed}\"}}"));

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        var corpo = await AjudanteJson.LerNoAsync(resposta);

        corpo["token"]!.GetValue<string>().Should().NotBeNullOrWhiteSpace();
        corpo["tipo"]!.GetValue<string>().Should().Be(TokenDto.EsquemaBearer);

        // O JWT compacto tem tres partes separadas por ponto (header.payload.assinatura).
        corpo["token"]!.GetValue<string>().Split('.').Should().HaveCount(3);

        // A expiracao tem que estar no futuro, senao o token nasceria inutil.
        corpo["expiraEm"]!.GetValue<DateTime>().Should().BeAfter(DateTime.UtcNow);
    }

    [Fact]
    public async Task Autenticar_ComSenhaIncorreta_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "auth/login",
            AjudanteJson.Corpo("""{ "login": "admin", "senha": "senha-errada-123" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 401,
            detalheEsperado: FabricaErros.CredenciaisInvalidas().Message);
    }

    [Fact]
    public async Task Autenticar_ComLoginInexistente_DeveResponder401ComAMesmaMensagem()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "auth/login",
            AjudanteJson.Corpo("""{ "login": "ninguem", "senha": "Furb@2026" }"""));

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Mesma mensagem do caso de senha errada, de proposito: responder de forma
        // diferente permitiria descobrir quais logins existem no sistema.
        await AjudanteJson.DeveSerProblemaAsync(
            resposta,
            statusEsperado: 401,
            detalheEsperado: FabricaErros.CredenciaisInvalidas().Message);
    }

    [Fact]
    public async Task Registrar_ComDadosValidos_DeveResponder201SemExporSenhaNemHash()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync("auth/registrar", AjudanteJson.Corpo(CorpoRegistroValido));

        resposta.StatusCode.Should().Be(HttpStatusCode.Created);

        // O seed cria admin (id 1) e operador (id 2), portanto o novo usuario e o 3.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "id": 3,
              "nome": "Renan",
              "login": "renan",
              "email": "renan@furb.br",
              "perfil": "ADMINISTRADOR"
            }
            """);

        var texto = await AjudanteJson.LerTextoAsync(resposta);

        texto.Should().NotContainEquivalentOf("senha", "a senha nunca pode voltar na resposta.");
        texto.Should().NotContainEquivalentOf("hash", "o hash da senha nunca pode voltar na resposta.");

        resposta.Headers.Location.Should().NotBeNull();
        resposta.Headers.Location!.ToString().Should().EndWith("/RestAPIFurb/auth/usuarios/3");
    }

    [Fact]
    public async Task Registrar_ComLoginJaCadastrado_DeveResponder409()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var primeira = await cliente.PostAsync("auth/registrar", AjudanteJson.Corpo(CorpoRegistroValido));

        primeira.StatusCode.Should().Be(HttpStatusCode.Created);

        using var segunda = await cliente.PostAsync("auth/registrar", AjudanteJson.Corpo(CorpoRegistroValido));

        segunda.StatusCode.Should().Be(HttpStatusCode.Conflict);
        await AjudanteJson.DeveSerProblemaAsync(
            segunda,
            statusEsperado: 409,
            detalheEsperado: "Ja existe um usuario com o login ou o e-mail informado.");
    }

    [Fact]
    public async Task Registrar_ComSenhaFraca_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        // Oito caracteres, mas sem nenhum numero: a politica exige letra e numero.
        using var resposta = await cliente.PostAsync(
            "auth/registrar",
            AjudanteJson.Corpo(
                """
                {
                  "nome": "Renan",
                  "email": "renan@furb.br",
                  "login": "renan",
                  "senha": "somenteletras",
                  "perfil": "OPERADOR"
                }
                """));

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problema = await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 400);

        problema["errors"]!.AsObject().ContainsKey("senha").Should().BeTrue();
    }

    [Fact]
    public async Task Registrar_ComEmailInvalido_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "auth/registrar",
            AjudanteJson.Corpo(
                """
                {
                  "nome": "Renan",
                  "email": "renan-furb.br",
                  "login": "renan",
                  "senha": "Furb@2026",
                  "perfil": "OPERADOR"
                }
                """));

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problema = await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 400);

        problema["errors"]!.AsObject().ContainsKey("email").Should().BeTrue();
    }

    [Fact]
    public async Task Registrar_ComPerfilInvalido_DeveResponder400()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.PostAsync(
            "auth/registrar",
            AjudanteJson.Corpo(
                """
                {
                  "nome": "Renan",
                  "email": "renan@furb.br",
                  "login": "renan",
                  "senha": "Furb@2026",
                  "perfil": "CHEFE"
                }
                """));

        resposta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problema = await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 400);

        problema["errors"]!.AsObject().ContainsKey("perfil").Should().BeTrue();
    }

    [Fact]
    public async Task Eu_ComTokenValido_DeveResponder200ComOsDadosDoAdministrador()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.GetAsync("auth/eu");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);

        // O identificador nao veio da rota nem do corpo: foi lido da claim "sub" do
        // token, depois de a assinatura ter sido validada.
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "id": 1,
              "nome": "Administrador",
              "login": "admin",
              "email": "admin@furb.br",
              "perfil": "ADMINISTRADOR"
            }
            """);
    }

    [Fact]
    public async Task Eu_SemToken_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente();

        using var resposta = await cliente.GetAsync("auth/eu");

        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }

    [Fact]
    public async Task Eu_ComTokenForjado_DeveResponder401()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = fabrica.CriarCliente().ComTokenForjado();

        using var resposta = await cliente.GetAsync("auth/eu");

        // O payload do token forjado diz "role: ADMINISTRADOR", mas a assinatura nao
        // confere com a chave secreta: a API recusa antes de olhar qualquer claim.
        resposta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 401, tituloEsperado: "Nao autenticado");
    }

    [Fact]
    public async Task ObterUsuarioPorId_ComPerfilOperador_DeveResponder403()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoOperadorAsync();

        using var resposta = await cliente.GetAsync("auth/usuarios/1");

        resposta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        await AjudanteJson.DeveSerProblemaAsync(resposta, statusEsperado: 403, tituloEsperado: "Acesso negado");
    }

    [Fact]
    public async Task ObterUsuarioPorId_ComPerfilAdministrador_DeveResponder200()
    {
        using var fabrica = new FabricaAplicacaoTeste();
        using var cliente = await fabrica.CriarCliente().AutenticarComoAdministradorAsync();

        using var resposta = await cliente.GetAsync("auth/usuarios/1");

        resposta.StatusCode.Should().Be(HttpStatusCode.OK);
        await AjudanteJson.DeveTerCorpoAsync(
            resposta,
            """
            {
              "id": 1,
              "nome": "Administrador",
              "login": "admin",
              "email": "admin@furb.br",
              "perfil": "ADMINISTRADOR"
            }
            """);
    }
}
