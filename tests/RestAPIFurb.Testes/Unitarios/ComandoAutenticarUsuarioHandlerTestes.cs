using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Aplicacao.Usuario.Comandos;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Aplicacao.Usuario.Requisicoes;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Infraestrutura.Seguranca;
using RestAPIFurb.Testes.Comum;
using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes do <see cref="ComandoAutenticarUsuarioHandler"/>. O hash e o real (BCrypt);
/// o emissor de token e um duble escrito a mao, que serve tambem como assercao: se ele
/// for chamado no caminho de credencial invalida, o teste acusa.
/// </summary>
public sealed class ComandoAutenticarUsuarioHandlerTestes
{
    private const string SenhaCorreta = "Furb@2026";

    [Fact]
    public async Task Handle_ComSenhaIncorreta_DeveFalharComCredenciaisInvalidasSemEmitirToken()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var hashSenha = new ServicoHashSenha();

        banco.InserirUsuario("admin", hashSenha.GerarHash(SenhaCorreta), PerfisUsuario.Administrador);

        var gerador = new GeradorTokenJwtFalso();
        var handler = new ComandoAutenticarUsuarioHandler(banco.Usuarios, hashSenha, gerador);

        var comando = new ComandoAutenticarUsuario
        {
            Dados = new AutenticarUsuarioRequisicao
            {
                Login = "admin",
                Senha = "senha-errada-123",
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsFailed.Should().BeTrue();

        // O tipo do erro e o que faz o AcoesBase responder 401 (e nao 400 ou 404).
        resultado.Errors.Should().ContainSingle().Which.Should().BeOfType<CredenciaisInvalidas>();
        resultado.Errors[0].Message.Should().Be(FabricaErros.CredenciaisInvalidas().Message);

        gerador.Chamadas.Should().Be(
            0,
            "nenhum token pode ser emitido para quem nao provou a identidade.");
    }

    [Fact]
    public async Task Handle_ComCredenciaisCorretas_DeveEmitirOTokenDoUsuarioAutenticado()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var hashSenha = new ServicoHashSenha();

        var usuario = banco.InserirUsuario(
            "admin",
            hashSenha.GerarHash(SenhaCorreta),
            PerfisUsuario.Administrador);

        var gerador = new GeradorTokenJwtFalso();
        var handler = new ComandoAutenticarUsuarioHandler(banco.Usuarios, hashSenha, gerador);

        var comando = new ComandoAutenticarUsuario
        {
            Dados = new AutenticarUsuarioRequisicao
            {
                Login = "admin",
                Senha = SenhaCorreta,
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Token.Should().Be(GeradorTokenJwtFalso.TokenDevolvido);
        resultado.Value.Tipo.Should().Be(TokenDto.EsquemaBearer);
        resultado.Value.ExpiraEm.Should().BeAfter(DateTime.UtcNow);

        gerador.Chamadas.Should().Be(1);
        gerador.UsuarioRecebido!.Id.Should().Be(usuario.Id);
    }

    /// <summary>
    /// Emissor de token de teste: nao assina nada, apenas registra que foi chamado e
    /// para qual usuario. Escrito a mao de proposito - o projeto nao usa biblioteca
    /// de dubles.
    /// </summary>
    private sealed class GeradorTokenJwtFalso : IGeradorTokenJwt
    {
        /// <summary>Valor devolvido no lugar de um JWT assinado.</summary>
        public const string TokenDevolvido = "token.de.teste";

        /// <summary>Quantidade de vezes que a emissao foi solicitada.</summary>
        public int Chamadas { get; private set; }

        /// <summary>Usuario recebido na ultima chamada.</summary>
        public UsuarioEntidade? UsuarioRecebido { get; private set; }

        /// <inheritdoc />
        public TokenGerado Gerar(UsuarioEntidade usuario)
        {
            Chamadas++;
            UsuarioRecebido = usuario;

            return new TokenGerado(TokenDevolvido, DateTime.UtcNow.AddHours(1));
        }
    }
}
