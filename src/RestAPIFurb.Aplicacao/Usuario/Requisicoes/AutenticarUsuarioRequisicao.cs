using System.ComponentModel.DataAnnotations;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;

namespace RestAPIFurb.Aplicacao.Usuario.Requisicoes;

public sealed class AutenticarUsuarioRequisicao : RequisicaoBase
{
    [Required(ErrorMessage = "O login e obrigatorio.")]
    [StringLength(60, ErrorMessage = "O login deve ter no maximo {1} caracteres.")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha e obrigatoria.")]
    [StringLength(100, ErrorMessage = "A senha deve ter no maximo {1} caracteres.")]
    public string Senha { get; set; } = string.Empty;
}
