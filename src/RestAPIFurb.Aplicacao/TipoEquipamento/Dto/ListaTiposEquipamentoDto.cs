using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Dto;

public sealed class ListaTiposEquipamentoDto
{
    [JsonPropertyOrder(1)]
    public IReadOnlyList<TipoEquipamentoDto> Tipos { get; init; } = Array.Empty<TipoEquipamentoDto>();
}
