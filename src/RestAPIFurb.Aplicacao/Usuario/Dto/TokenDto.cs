using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Usuario.Dto;

public sealed class TokenDto
{
    public const string EsquemaBearer = "Bearer";

    [JsonPropertyOrder(1)]
    public string Token { get; init; } = string.Empty;

    [JsonPropertyOrder(2)]
    public string Tipo { get; init; } = EsquemaBearer;

    [JsonPropertyOrder(3)]
    public DateTime ExpiraEm { get; init; }
}
