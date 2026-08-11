using System.Text.Json.Serialization;
using RestAPIFurb.Aplicacao.Comum.Dto;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Dto;

public sealed class TipoEquipamentoDto : EntidadeDtoBase
{
    [JsonPropertyOrder(2)]
    public string Nome { get; init; } = string.Empty;
}
