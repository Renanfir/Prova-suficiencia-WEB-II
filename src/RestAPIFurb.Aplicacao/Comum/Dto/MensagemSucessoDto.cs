using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Comum.Dto;

public sealed class MensagemSucessoDto
{
    public const string TextoEquipamentoRemovido = "equipamento removido";

    public const string TextoTipoRemovido = "tipo removido";

    [JsonPropertyOrder(1)]
    public TextoSucessoDto Success { get; init; } = null!;

    public static MensagemSucessoDto De(string texto) =>
        new() { Success = new TextoSucessoDto { Text = texto } };
}

public sealed class TextoSucessoDto
{
    [JsonPropertyOrder(1)]
    public string Text { get; init; } = string.Empty;
}
