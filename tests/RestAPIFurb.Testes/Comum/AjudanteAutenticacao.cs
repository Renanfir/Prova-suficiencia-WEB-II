using System.Net;
using System.Net.Http.Headers;
using RestAPIFurb.Api.Inicializacao;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Testes.Comum;

/// <summary>
/// Extensoes que fazem o login e anexam o token JWT ao cliente HTTP de teste.
/// </summary>
public static class AjudanteAutenticacao
{
    /// <summary>Autentica e devolve apenas o token, sem alterar o cliente.</summary>
    /// <param name="cliente">Cliente HTTP de teste.</param>
    /// <param name="login">Login cadastrado.</param>
    /// <param name="senha">Senha em texto puro.</param>
    public static async Task<string> ObterTokenAsync(this HttpClient cliente, string login, string senha)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        var corpo = AjudanteJson.Corpo($"{{\"login\":\"{login}\",\"senha\":\"{senha}\"}}");

        using var resposta = await cliente.PostAsync("auth/login", corpo);

        resposta.StatusCode.Should().Be(
            HttpStatusCode.OK,
            $"o login '{login}' precisa funcionar para o teste fazer sentido.");

        var no = await AjudanteJson.LerNoAsync(resposta);
        var token = no["token"]!.GetValue<string>();

        token.Should().NotBeNullOrWhiteSpace();

        return token;
    }

    /// <summary>
    /// Autentica com a senha padrao do seed e passa a enviar o header
    /// <c>Authorization: Bearer &lt;token&gt;</c> em todas as requisicoes seguintes.
    /// </summary>
    /// <param name="cliente">Cliente HTTP de teste.</param>
    /// <param name="login">Login cadastrado no seed.</param>
    public static async Task<HttpClient> AutenticarComoAsync(this HttpClient cliente, string login)
    {
        var token = await cliente.ObterTokenAsync(login, InicializadorBancoDados.SenhaPadraoSeed);

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TokenDto.EsquemaBearer, token);

        return cliente;
    }

    /// <summary>Autentica como o usuario de perfil <see cref="PerfisUsuario.Administrador"/>.</summary>
    /// <param name="cliente">Cliente HTTP de teste.</param>
    public static Task<HttpClient> AutenticarComoAdministradorAsync(this HttpClient cliente) =>
        cliente.AutenticarComoAsync(InicializadorBancoDados.LoginAdministrador);

    /// <summary>
    /// Autentica como o usuario de perfil <see cref="PerfisUsuario.Operador"/>, usado
    /// para provar a diferenca entre 401 (nao autenticado) e 403 (sem permissao).
    /// </summary>
    /// <param name="cliente">Cliente HTTP de teste.</param>
    public static Task<HttpClient> AutenticarComoOperadorAsync(this HttpClient cliente) =>
        cliente.AutenticarComoAsync(InicializadorBancoDados.LoginOperador);

    /// <summary>
    /// Anexa um token sintaticamente valido mas com assinatura invalida.
    /// </summary>
    /// <param name="cliente">Cliente HTTP de teste.</param>
    public static HttpClient ComTokenForjado(this HttpClient cliente)
    {
        ArgumentNullException.ThrowIfNull(cliente);

        const string TokenForjado =
            "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9"
            + ".eyJzdWIiOiIxIiwicm9sZSI6IkFETUlOSVNUUkFET1IifQ"
            + ".assinatura-que-nao-confere-com-a-chave-secreta";

        cliente.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(TokenDto.EsquemaBearer, TokenForjado);

        return cliente;
    }
}
