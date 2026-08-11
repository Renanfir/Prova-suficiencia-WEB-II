using System.ComponentModel.DataAnnotations;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Aplicacao.TipoEquipamento.Requisicoes;
using RestAPIFurb.Aplicacao.Usuario.Requisicoes;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes das DataAnnotations e do <see cref="IValidatableObject"/> das requisicoes
/// de entrada (o corpo que o cliente envia).
/// </summary>
public sealed class ValidacaoDtosTestes
{
    [Fact]
    public void CriarEquipamentoRequisicao_SemNome_DeveSerInvalido()
    {
        var dto = new CriarEquipamentoRequisicao
        {
            Nome = string.Empty,
            Tipo = new CriarTipoEquipamentoRequisicao { Id = 3 },
        };

        var erros = Validar(dto);

        erros.Should().NotBeEmpty();
        DeveTerErroNoCampo(erros, nameof(CriarEquipamentoRequisicao.Nome));
    }

    [Fact]
    public void CriarEquipamentoRequisicao_ComNomeDeUmCaractere_DeveSerInvalido()
    {
        var dto = new CriarEquipamentoRequisicao
        {
            Nome = "A",
            Tipo = new CriarTipoEquipamentoRequisicao { Id = 3 },
        };

        var erros = Validar(dto);

        DeveTerErroNoCampo(erros, nameof(CriarEquipamentoRequisicao.Nome));
    }

    [Fact]
    public void CriarEquipamentoRequisicao_ComTipoVazio_DeveSerInvalidoPelaRegraCombinada()
    {
        var dto = new CriarEquipamentoRequisicao
        {
            Nome = "Imp HP",

            // Nem id nem nome: cada propriedade, isolada, e valida (Id 0 passa no
            // Range e Nome nulo passa no StringLength). O que reprova e a regra que
            // olha as duas ao mesmo tempo, implementada em IValidatableObject.
            Tipo = new CriarTipoEquipamentoRequisicao(),
        };

        var erros = Validar(dto);

        erros.Should().NotBeEmpty();
        DeveTerErroNoCampo(erros, nameof(CriarEquipamentoRequisicao.Tipo));
        erros.Should().Contain(erro => erro.ErrorMessage == "Informe o id ou o nome do tipo do equipamento.");
    }

    [Fact]
    public void CriarEquipamentoRequisicao_ComNomeETipoIdentificado_DeveSerValido()
    {
        var dto = new CriarEquipamentoRequisicao
        {
            Nome = "Imp HP",
            Tipo = new CriarTipoEquipamentoRequisicao { Id = 3, Nome = "Impressora" },
        };

        Validar(dto).Should().BeEmpty();
    }

    [Fact]
    public void CriarEquipamentoRequisicao_InformandoApenasONomeDoTipo_DeveSerValido()
    {
        var dto = new CriarEquipamentoRequisicao
        {
            Nome = "Scanner Kodak",
            Tipo = new CriarTipoEquipamentoRequisicao { Nome = "Digitalizacao" },
        };

        // Informar so o nome e um caminho previsto pelo enunciado: o tipo e localizado
        // ou criado pelo handler do comando de criacao.
        Validar(dto).Should().BeEmpty();
    }

    [Fact]
    public void RegistrarUsuarioRequisicao_ComOExemploDoEnunciado_DeveSerValido()
    {
        var dto = CriarUsuarioValido();

        Validar(dto).Should().BeEmpty();
    }

    [Fact]
    public void RegistrarUsuarioRequisicao_ComSenhaSemNumero_DeveSerInvalido()
    {
        var dto = CriarUsuarioValido();
        dto.Senha = "somenteletras";

        var erros = Validar(dto);

        // A politica exige ao menos uma letra e um numero: o tamanho, sozinho, nao
        // torna a senha aceitavel.
        DeveTerErroNoCampo(erros, nameof(RegistrarUsuarioRequisicao.Senha));
    }

    [Fact]
    public void RegistrarUsuarioRequisicao_ComSenhaCurta_DeveSerInvalido()
    {
        var dto = CriarUsuarioValido();
        dto.Senha = "Ab1";

        DeveTerErroNoCampo(Validar(dto), nameof(RegistrarUsuarioRequisicao.Senha));
    }

    [Fact]
    public void RegistrarUsuarioRequisicao_ComEmailInvalido_DeveSerInvalido()
    {
        var dto = CriarUsuarioValido();
        dto.Email = "renan-furb.br";

        DeveTerErroNoCampo(Validar(dto), nameof(RegistrarUsuarioRequisicao.Email));
    }

    [Fact]
    public void RegistrarUsuarioRequisicao_ComPerfilChefe_DeveSerInvalido()
    {
        var dto = CriarUsuarioValido();
        dto.Perfil = "CHEFE";

        var erros = Validar(dto);

        DeveTerErroNoCampo(erros, nameof(RegistrarUsuarioRequisicao.Perfil));
        erros.Should().Contain(erro => erro.ErrorMessage == "O perfil deve ser ADMINISTRADOR ou OPERADOR.");
    }

    [Fact]
    public void NovoTipoEquipamentoRequisicao_ComNomeDeUmCaractere_DeveSerInvalido()
    {
        var dto = new NovoTipoEquipamentoRequisicao { Nome = "C" };

        DeveTerErroNoCampo(Validar(dto), nameof(NovoTipoEquipamentoRequisicao.Nome));
    }

    /// <summary>Corpo de cadastro identico ao exemplo do enunciado.</summary>
    private static RegistrarUsuarioRequisicao CriarUsuarioValido() => new()
    {
        Nome = "Renan",
        Email = "renan@furb.br",
        Login = "renan",
        Senha = "Furb@2026",
        Perfil = PerfisUsuario.Administrador,
    };

    /// <summary>
    /// Executa o mesmo validador que o MVC usa, com <c>validateAllProperties</c>
    /// ligado (sem isso, apenas os atributos <c>[Required]</c> seriam avaliados).
    /// </summary>
    /// <param name="dto">Objeto a validar.</param>
    private static List<ValidationResult> Validar(object dto)
    {
        var resultados = new List<ValidationResult>();
        var contexto = new ValidationContext(dto, serviceProvider: null, items: null);

        Validator.TryValidateObject(dto, contexto, resultados, validateAllProperties: true);

        return resultados;
    }

    /// <summary>Confere que existe pelo menos um erro associado ao campo informado.</summary>
    /// <param name="erros">Erros devolvidos pelo validador.</param>
    /// <param name="campo">Nome da propriedade esperada.</param>
    private static void DeveTerErroNoCampo(List<ValidationResult> erros, string campo)
    {
        erros.Should().Contain(
            erro => erro.MemberNames.Contains(campo),
            $"o campo {campo} deveria ter sido reprovado pela validacao.");
    }
}
