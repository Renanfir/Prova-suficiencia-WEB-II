using System.ComponentModel.DataAnnotations;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Requisicoes;

public sealed class CriarTipoEquipamentoRequisicao
{
    [Range(0, int.MaxValue, ErrorMessage = "O id do tipo nao pode ser negativo.")]
    public int Id { get; set; }

    [StringLength(
        TipoEquipamentoEntidade.TamanhoMaximoNome,
        MinimumLength = TipoEquipamentoEntidade.TamanhoMinimoNome,
        ErrorMessage = "O nome do tipo deve ter entre {2} e {1} caracteres.")]
    public string? Nome { get; set; }
}
