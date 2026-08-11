using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Equipamento.Consultas;

public sealed class ConsultarEquipamentosPorFiltroHandler(IEquipamentoRepositorio equipamentos)
    : IRequestHandler<ConsultarEquipamentosPorFiltro, Result<ListaEquipamentosDto>>
{
    public async ValueTask<Result<ListaEquipamentosDto>> Handle(
        ConsultarEquipamentosPorFiltro requisicao,
        CancellationToken cancelamento)
    {
        var encontrados = await equipamentos.ListarAsync(requisicao.Nome, requisicao.TipoId, cancelamento);

        // Colecao vazia continua sendo 200 OK com array vazio - o recurso "colecao"
        // existe, apenas nao tem itens. 404 aqui seria erro conceitual.
        return Result.Ok(MapeadorEquipamento.ParaLista(encontrados));
    }
}
