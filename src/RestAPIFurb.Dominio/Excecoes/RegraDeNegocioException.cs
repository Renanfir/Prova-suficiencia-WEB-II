namespace RestAPIFurb.Dominio.Excecoes;

public sealed class RegraDeNegocioException : Exception
{
    private RegraDeNegocioException(string mensagem, bool ehConflito)
        : base(mensagem)
    {
        EhConflito = ehConflito;
    }

    public bool EhConflito { get; }

    public static RegraDeNegocioException Conflito(string mensagem) =>
        new(mensagem, ehConflito: true);

    public static RegraDeNegocioException RequisicaoInvalida(string mensagem) =>
        new(mensagem, ehConflito: false);
}
