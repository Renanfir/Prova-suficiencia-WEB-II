using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Comum.Dto;

public sealed class SaudeDto
{
    public const string StatusOk = "ok";

    [JsonPropertyOrder(1)]
    public string Status { get; init; } = StatusOk;
}
