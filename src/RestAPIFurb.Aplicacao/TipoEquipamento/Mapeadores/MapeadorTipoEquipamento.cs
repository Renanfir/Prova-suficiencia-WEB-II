using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Mapeadores;

public static class MapeadorTipoEquipamento
{
    public static TipoEquipamentoDto ParaDto(TipoEquipamentoEntidade tipo)
    {
        ArgumentNullException.ThrowIfNull(tipo);

        return new TipoEquipamentoDto
        {
            Id = tipo.Id,
            Nome = tipo.Nome,
        };
    }

    public static ListaTiposEquipamentoDto ParaLista(IEnumerable<TipoEquipamentoEntidade> tipos)
    {
        ArgumentNullException.ThrowIfNull(tipos);

        return new ListaTiposEquipamentoDto
        {
            Tipos = tipos.Select(ParaDto).ToList(),
        };
    }
}
