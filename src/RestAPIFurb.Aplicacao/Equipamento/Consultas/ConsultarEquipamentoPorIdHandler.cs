using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Equipamento.Consultas;

public sealed class ConsultarEquipamentoPorIdHandler(IEquipamentoRepositorio equipamentos)
    : IRequestHandler<ConsultarEquipamentoPorId, Result<EquipamentoDto>>
{
    public async ValueTask<Result<EquipamentoDto>> Handle(
        ConsultarEquipamentoPorId requisicao,
        CancellationToken cancelamento)
    {
        var equipamento = await equipamentos.ObterPorIdAsync(requisicao.Id, cancelamento);

        if (equipamento is null)
        {
            return Result.Fail<EquipamentoDto>(FabricaErros.EquipamentoNaoEncontrado(requisicao.Id));
        }

        return Result.Ok(MapeadorEquipamento.ParaDto(equipamento));
    }
}
