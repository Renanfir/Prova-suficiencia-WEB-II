using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Aplicacao.Usuario.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;
using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Aplicacao.Usuario.Comandos;

public sealed class ComandoRegistrarUsuarioHandler(
    IUsuarioRepositorio usuarios,
    IUnidadeDeTrabalho unidadeDeTrabalho,
    IServicoHashSenha hashSenha)
    : IRequestHandler<ComandoRegistrarUsuario, Result<UsuarioDto>>
{
    public async ValueTask<Result<UsuarioDto>> Handle(
        ComandoRegistrarUsuario comando,
        CancellationToken cancelamento)
    {
        var login = (comando.Dados.Login ?? string.Empty).Trim();
        var email = (comando.Dados.Email ?? string.Empty).Trim();

        if (await usuarios.ExisteComLoginOuEmailAsync(login, email, cancelamento))
        {
            return Result.Fail<UsuarioDto>(FabricaErros.UsuarioDuplicado());
        }

        // A senha em texto puro morre aqui: para a entidade so vai o hash, e nem a
        // entidade nem o DTO de resposta tem como devolve-la.
        var usuario = new UsuarioEntidade(
            comando.Dados.Nome,
            email,
            login,
            hashSenha.GerarHash(comando.Dados.Senha),
            comando.Dados.Perfil);

        usuarios.Adicionar(usuario);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MapeadorUsuario.ParaDto(usuario));
    }
}
