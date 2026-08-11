using RestAPIFurb.Aplicacao.Comum.Consultas;
using RestAPIFurb.Aplicacao.Equipamento.Dto;

namespace RestAPIFurb.Aplicacao.Equipamento.Consultas;

public sealed class ConsultarEquipamentosPorFiltro : ConsultarListaBase<ListaEquipamentosDto>
{
    public string? Nome { get; init; }

    public int? TipoId { get; init; }
}
