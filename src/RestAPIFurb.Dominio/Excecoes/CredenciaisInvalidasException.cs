namespace RestAPIFurb.Dominio.Excecoes;

public sealed class CredenciaisInvalidasException : Exception
{
    public const string MensagemPadrao = "Login ou senha invalidos.";

    public CredenciaisInvalidasException()
        : base(MensagemPadrao)
    {
    }
}
