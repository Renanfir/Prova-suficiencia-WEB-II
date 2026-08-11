using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Dominio.Entidades;

public sealed class Usuario
{
    public const int TamanhoMaximoNome = 120;

    public const int TamanhoMaximoEmail = 160;

    public const int TamanhoMaximoLogin = 60;

    public const int TamanhoMaximoSenhaHash = 200;

    private Usuario()
    {
    }

    public Usuario(string? nome, string? email, string? login, string? senhaHash, string? perfil)
    {
        Nome = ExigirTexto(nome, "nome do usuario", TamanhoMaximoNome);
        Email = ExigirEmail(email);
        Login = ExigirTexto(login, "login do usuario", TamanhoMaximoLogin);
        SenhaHash = ExigirTexto(senhaHash, "hash da senha", TamanhoMaximoSenhaHash);
        Perfil = ExigirPerfil(perfil);
        DataCriacao = DateTime.UtcNow;
    }

    public int Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string Login { get; private set; } = string.Empty;

    public string SenhaHash { get; private set; } = string.Empty;

    public string Perfil { get; private set; } = PerfisUsuario.Operador;

    public DateTime DataCriacao { get; private set; }

    public bool EhAdministrador() => Perfil == PerfisUsuario.Administrador;

    private static string ExigirTexto(string? valor, string descricao, int tamanhoMaximo)
    {
        var normalizado = (valor ?? string.Empty).Trim();

        if (normalizado.Length == 0)
        {
            throw RegraDeNegocioException.RequisicaoInvalida($"O {descricao} e obrigatorio.");
        }

        if (normalizado.Length > tamanhoMaximo)
        {
            throw RegraDeNegocioException.RequisicaoInvalida(
                $"O {descricao} deve ter no maximo {tamanhoMaximo} caracteres.");
        }

        return normalizado;
    }

    private static string ExigirEmail(string? email)
    {
        var normalizado = ExigirTexto(email, "e-mail do usuario", TamanhoMaximoEmail);

        // Verificacao minima e proposital: a validacao completa de formato fica no
        // DTO de entrada, com [EmailAddress]. Aqui garantimos apenas que a entidade
        // nunca guarde algo que claramente nao e um e-mail.
        var posicaoArroba = normalizado.IndexOf('@');
        var ehFormatoAceitavel = posicaoArroba > 0
                                 && posicaoArroba < normalizado.Length - 1
                                 && !normalizado.Contains(' ');

        if (!ehFormatoAceitavel)
        {
            throw RegraDeNegocioException.RequisicaoInvalida("O e-mail informado nao e valido.");
        }

        return normalizado;
    }

    private static string ExigirPerfil(string? perfil)
    {
        var normalizado = (perfil ?? string.Empty).Trim().ToUpperInvariant();

        if (!PerfisUsuario.EhValido(normalizado))
        {
            throw RegraDeNegocioException.RequisicaoInvalida(
                $"O perfil deve ser {PerfisUsuario.Administrador} ou {PerfisUsuario.Operador}.");
        }

        return normalizado;
    }
}
