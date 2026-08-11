using System.ComponentModel.DataAnnotations;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Requisicoes;

public sealed class NovoTipoEquipamentoRequisicao : RequisicaoBase
{
    [Required(ErrorMessage = "O nome do tipo e obrigatorio.")]
    [StringLength(
        TipoEquipamentoEntidade.TamanhoMaximoNome,
        MinimumLength = TipoEquipamentoEntidade.TamanhoMinimoNome,
        ErrorMessage = "O nome do tipo deve ter entre {2} e {1} caracteres.")]
    public string Nome { get; set; } = string.Empty;
}
