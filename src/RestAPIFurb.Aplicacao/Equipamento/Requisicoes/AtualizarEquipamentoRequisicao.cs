using System.Text.Json.Serialization;
using RestAPIFurb.Aplicacao.Comum;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;
using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Requisicoes;

public sealed class AtualizarEquipamentoRequisicao : RequisicaoBase
{
    [TamanhoTextoOpcional(
        EquipamentoEntidade.TamanhoMinimoNome,
        EquipamentoEntidade.TamanhoMaximoNome,
        ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    public Opcional<string?> Nome { get; init; }

    public Opcional<AtualizarTipoEquipamentoRequisicao?> Tipo { get; init; }

    [JsonIgnore]
    public bool NenhumCampoInformado => !Nome.Definido && !Tipo.Definido;
}
