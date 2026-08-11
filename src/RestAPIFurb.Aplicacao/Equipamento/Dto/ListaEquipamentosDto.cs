using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Equipamento.Dto;

public sealed class ListaEquipamentosDto
{
    [JsonPropertyOrder(1)]
    public IReadOnlyList<EquipamentoDto> Equipamentos { get; init; } = Array.Empty<EquipamentoDto>();
}
