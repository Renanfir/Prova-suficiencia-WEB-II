using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Usuario.Dto;
using RestAPIFurb.Aplicacao.Usuario.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Usuario.Consultas;

public sealed class ConsultarUsuarioPorIdHandler(IUsuarioRepositorio usuarios)
    : IRequestHandler<ConsultarUsuarioPorId, Result<UsuarioDto>>
{
    public async ValueTask<Result<UsuarioDto>> Handle(
        ConsultarUsuarioPorId consulta,
        CancellationToken cancelamento)
    {
        var usuario = await usuarios.ObterPorIdAsync(consulta.Id, cancelamento);

        if (usuario is null)
        {
            return Result.Fail<UsuarioDto>(FabricaErros.UsuarioNaoEncontrado(consulta.Id));
        }

        return Result.Ok(MapeadorUsuario.ParaDto(usuario));
    }
}
