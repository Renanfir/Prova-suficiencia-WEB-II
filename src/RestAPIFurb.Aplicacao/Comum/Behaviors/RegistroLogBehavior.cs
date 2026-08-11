using System.Diagnostics;
using FluentResults;
using Mediator;
using Microsoft.Extensions.Logging;

namespace RestAPIFurb.Aplicacao.Comum.Behaviors;

public sealed class RegistroLogBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IMessage
    where TResponse : IResultBase
{
    private readonly ILogger<RegistroLogBehavior<TRequest, TResponse>> _registrador;

    public RegistroLogBehavior(ILogger<RegistroLogBehavior<TRequest, TResponse>> registrador)
    {
        _registrador = registrador;
    }

    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        var nomeMensagem = typeof(TRequest).Name;
        var cronometro = Stopwatch.StartNew();

        _registrador.LogInformation("Despachando {Mensagem}.", nomeMensagem);

        var resultado = await next(message, cancellationToken);

        cronometro.Stop();

        if (resultado.IsFailed)
        {
            _registrador.LogWarning(
                "{Mensagem} falhou em {Duracao} ms: {Erros}",
                nomeMensagem,
                cronometro.ElapsedMilliseconds,
                string.Join(" | ", resultado.Errors.Select(erro => erro.Message)));
        }
        else
        {
            _registrador.LogInformation(
                "{Mensagem} concluida em {Duracao} ms.",
                nomeMensagem,
                cronometro.ElapsedMilliseconds);
        }

        return resultado;
    }
}
