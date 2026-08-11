using System.ComponentModel.DataAnnotations;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;
using RestAPIFurb.Dominio.Entidades;
using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Aplicacao.Usuario.Requisicoes;

public sealed class RegistrarUsuarioRequisicao : RequisicaoBase
{
    [Required(ErrorMessage = "O nome e obrigatorio.")]
    [StringLength(
        UsuarioEntidade.TamanhoMaximoNome,
        MinimumLength = 2,
        ErrorMessage = "O nome deve ter entre {2} e {1} caracteres.")]
    public string Nome { get; set; } = string.Empty;

    [Required(ErrorMessage = "O e-mail e obrigatorio.")]
    [EmailAddress(ErrorMessage = "O e-mail informado nao e valido.")]
    [StringLength(UsuarioEntidade.TamanhoMaximoEmail, ErrorMessage = "O e-mail deve ter no maximo {1} caracteres.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "O login e obrigatorio.")]
    [StringLength(
        UsuarioEntidade.TamanhoMaximoLogin,
        MinimumLength = 3,
        ErrorMessage = "O login deve ter entre {2} e {1} caracteres.")]
    [RegularExpression(
        "^[A-Za-z0-9._-]+$",
        ErrorMessage = "O login aceita apenas letras, numeros, ponto, hifen e sublinhado.")]
    public string Login { get; set; } = string.Empty;

    [Required(ErrorMessage = "A senha e obrigatoria.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "A senha deve ter entre {2} e {1} caracteres.")]
    [RegularExpression(
        @"^(?=.*[A-Za-z])(?=.*[0-9]).{8,100}$",
        ErrorMessage = "A senha deve conter ao menos uma letra e um numero.")]
    public string Senha { get; set; } = string.Empty;

    [Required(ErrorMessage = "O perfil e obrigatorio.")]
    [RegularExpression(
        PerfisUsuario.ExpressaoRegularPerfilValido,
        ErrorMessage = "O perfil deve ser ADMINISTRADOR ou OPERADOR.")]
    public string Perfil { get; set; } = PerfisUsuario.Operador;
}
