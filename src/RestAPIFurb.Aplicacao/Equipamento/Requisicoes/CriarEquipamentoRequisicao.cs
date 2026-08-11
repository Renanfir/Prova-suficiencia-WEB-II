using System.ComponentModel.DataAnnotations;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;
using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Requisicoes;

public sealed class CriarEquipamentoRequisicao : RequisicaoBase, IValidatableObject
{
    [Required(ErrorMessage = "O nome do equipamento e obrigatorio.")]
    [StringLength(
        EquipamentoEntidade.TamanhoMaximoNome,
        MinimumLength = EquipamentoEntidade.TamanhoMinimoNome,
        ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O tipo do equipamento e obrigatorio.")]
    public CriarTipoEquipamentoRequisicao Tipo { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(ValidationContext contexto)
    {
        if (Tipo is null)
        {
            yield break;
        }

        var informouId = Tipo.Id > 0;
        var informouNome = !string.IsNullOrWhiteSpace(Tipo.Nome);

        if (!informouId && !informouNome)
        {
            yield return new ValidationResult(
                "Informe o id ou o nome do tipo do equipamento.",
                new[] { nameof(Tipo) });
        }
    }
}
