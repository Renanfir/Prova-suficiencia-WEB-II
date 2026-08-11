using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Comum.Dto;

public abstract class EntidadeDtoBase
{
    [JsonPropertyOrder(1)]
    public int Id { get; init; }
}
