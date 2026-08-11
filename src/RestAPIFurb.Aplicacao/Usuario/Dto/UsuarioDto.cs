using System.Text.Json.Serialization;
using RestAPIFurb.Aplicacao.Comum.Dto;

namespace RestAPIFurb.Aplicacao.Usuario.Dto;

public sealed class UsuarioDto : EntidadeDtoBase
{
    [JsonPropertyOrder(2)]
    public string Nome { get; init; } = string.Empty;

    [JsonPropertyOrder(3)]
    public string Login { get; init; } = string.Empty;

    [JsonPropertyOrder(4)]
    public string Email { get; init; } = string.Empty;

    [JsonPropertyOrder(5)]
    public string Perfil { get; init; } = string.Empty;
}
