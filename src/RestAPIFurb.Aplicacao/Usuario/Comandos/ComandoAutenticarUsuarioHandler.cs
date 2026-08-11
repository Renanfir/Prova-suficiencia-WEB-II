using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Usuario.Comandos;

public sealed class ComandoAutenticarUsuarioHandler(
    IUsuarioRepositorio usuarios,
    IServicoHashSenha hashSenha,
    IGeradorTokenJwt geradorToken)
    : IRequestHandler<ComandoAutenticarUsuario, Result<TokenDto>>
{
    public async ValueTask<Result<TokenDto>> Handle(
        ComandoAutenticarUsuario comando,
        CancellationToken cancelamento)
    {
        var login = (comando.Dados.Login ?? string.Empty).Trim();
        var usuario = await usuarios.ObterPorLoginAsync(login, cancelamento);

        // Um unico erro para "usuario inexistente" e "senha errada": responder de
        // forma diferente permitiria descobrir quais logins existem.
        if (usuario is null || !hashSenha.Verificar(comando.Dados.Senha ?? string.Empty, usuario.SenhaHash))
        {
            return Result.Fail<TokenDto>(FabricaErros.CredenciaisInvalidas());
        }

        var token = geradorToken.Gerar(usuario);

        return Result.Ok(new TokenDto
        {
            Token = token.Token,
            Tipo = TokenDto.EsquemaBearer,
            ExpiraEm = token.ExpiraEmUtc,
        });
    }
}
