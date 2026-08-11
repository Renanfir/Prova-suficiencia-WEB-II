using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Consultas;

public sealed class ConsultarTipoEquipamentoPorIdHandler(ITipoEquipamentoRepositorio tipos)
    : IRequestHandler<ConsultarTipoEquipamentoPorId, Result<TipoEquipamentoDto>>
{
    public async ValueTask<Result<TipoEquipamentoDto>> Handle(
        ConsultarTipoEquipamentoPorId requisicao,
        CancellationToken cancelamento)
    {
        var tipo = await tipos.ObterPorIdAsync(requisicao.Id, cancelamento);

        if (tipo is null)
        {
            return Result.Fail<TipoEquipamentoDto>(
                FabricaErros.TipoEquipamentoNaoEncontrado(requisicao.Id));
        }

        return Result.Ok(MapeadorTipoEquipamento.ParaDto(tipo));
    }
}
