using System.Text.Json.Serialization;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;

namespace RestAPIFurb.Aplicacao.Equipamento.Dto;

public sealed class EquipamentoDto : EntidadeDtoBase
{
    [JsonPropertyOrder(2)]
    public string Nome { get; init; } = string.Empty;

    [JsonPropertyOrder(3)]
    public TipoEquipamentoDto Tipo { get; init; } = null!;
}
