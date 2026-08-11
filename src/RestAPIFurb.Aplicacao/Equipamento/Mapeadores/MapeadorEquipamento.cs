using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Mapeadores;
using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Mapeadores;

public static class MapeadorEquipamento
{
    public static EquipamentoDto ParaDto(EquipamentoEntidade equipamento)
    {
        ArgumentNullException.ThrowIfNull(equipamento);

        var tipo = equipamento.Tipo
                   ?? throw new InvalidOperationException(
                       "O tipo do equipamento nao foi carregado. Verifique se a consulta usa Include(e => e.Tipo).");

        return new EquipamentoDto
        {
            Id = equipamento.Id,
            Nome = equipamento.Nome,

            // O objeto "tipo" aninhado e montado pelo mapeador da propria feature de
            // tipo: a forma do JSON do tipo tem um unico lugar de definicao.
            Tipo = MapeadorTipoEquipamento.ParaDto(tipo),
        };
    }

    public static ListaEquipamentosDto ParaLista(IEnumerable<EquipamentoEntidade> equipamentos)
    {
        ArgumentNullException.ThrowIfNull(equipamentos);

        return new ListaEquipamentosDto
        {
            Equipamentos = equipamentos.Select(ParaDto).ToList(),
        };
    }
}
