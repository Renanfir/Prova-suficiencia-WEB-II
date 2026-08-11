using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Consultas;

public sealed class ConsultarTiposEquipamentoHandler(ITipoEquipamentoRepositorio tipos)
    : IRequestHandler<ConsultarTiposEquipamento, Result<ListaTiposEquipamentoDto>>
{
    public async ValueTask<Result<ListaTiposEquipamentoDto>> Handle(
        ConsultarTiposEquipamento requisicao,
        CancellationToken cancelamento)
    {
        var encontrados = await tipos.ListarAsync(cancelamento);

        return Result.Ok(MapeadorTipoEquipamento.ParaLista(encontrados));
    }
}
