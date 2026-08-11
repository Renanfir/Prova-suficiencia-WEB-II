using System.ComponentModel.DataAnnotations;
using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Comum.Interfaces;

namespace RestAPIFurb.Aplicacao.Comum.Behaviors;

public sealed class ValidacaoDataAnnotationsBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull, IMessage
    where TResponse : IResultBase
{
    public async ValueTask<TResponse> Handle(
        TRequest message,
        MessageHandlerDelegate<TRequest, TResponse> next,
        CancellationToken cancellationToken)
    {
        if (message is IComandoComDadosValidaveis comandoValidavel)
        {
            var dados = comandoValidavel.ObterDadosParaValidacao();
            var contexto = new ValidationContext(dados);
            var resultados = new List<ValidationResult>();

            if (!Validator.TryValidateObject(dados, contexto, resultados, validateAllProperties: true))
            {
                var mensagem = string.Join(
                    " ",
                    resultados
                        .Where(resultado => !string.IsNullOrWhiteSpace(resultado.ErrorMessage))
                        .Select(resultado => resultado.ErrorMessage));

                return CriarResultadoFalho(
                    string.IsNullOrWhiteSpace(mensagem) ? "Requisicao invalida." : mensagem);
            }
        }

        return await next(message, cancellationToken);
    }

    private static TResponse CriarResultadoFalho(string mensagem)
    {
        var tipoResposta = typeof(TResponse);

        if (tipoResposta == typeof(Result))
        {
            return (TResponse)(object)Result.Fail(new RequisicaoInvalida(mensagem));
        }

        var tipoValor = tipoResposta.GetGenericArguments()[0];

        var metodoFail = typeof(Result).GetMethods()
            .First(metodo => metodo.Name == nameof(Result.Fail)
                             && metodo.IsGenericMethodDefinition
                             && metodo.GetParameters().Length == 1
                             && metodo.GetParameters()[0].ParameterType == typeof(IError))
            .MakeGenericMethod(tipoValor);

        return (TResponse)metodoFail.Invoke(null, new object[] { new RequisicaoInvalida(mensagem) })!;
    }
}
