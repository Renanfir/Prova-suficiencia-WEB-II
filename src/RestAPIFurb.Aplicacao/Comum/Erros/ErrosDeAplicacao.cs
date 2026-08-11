using FluentResults;

namespace RestAPIFurb.Aplicacao.Comum.Erros;

public abstract class ErroDeAplicacao : Error
{
    protected ErroDeAplicacao(string mensagem)
        : base(mensagem)
    {
    }
}

public sealed class EntidadeNaoExiste : ErroDeAplicacao
{
    public EntidadeNaoExiste(string mensagem)
        : base(mensagem)
    {
    }
}

public sealed class Conflito : ErroDeAplicacao
{
    public Conflito(string mensagem)
        : base(mensagem)
    {
    }
}

public sealed class RequisicaoInvalida : ErroDeAplicacao
{
    public RequisicaoInvalida(string mensagem)
        : base(mensagem)
    {
    }
}

public sealed class CredenciaisInvalidas : ErroDeAplicacao
{
    public CredenciaisInvalidas(string mensagem)
        : base(mensagem)
    {
    }
}

public sealed class AcaoProibida : ErroDeAplicacao
{
    public AcaoProibida(string mensagem)
        : base(mensagem)
    {
    }
}
