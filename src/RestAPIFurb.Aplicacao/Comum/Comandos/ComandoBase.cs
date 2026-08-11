using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Interfaces;
using RestAPIFurb.Aplicacao.Comum.Requisicoes;

namespace RestAPIFurb.Aplicacao.Comum.Comandos;

public abstract class ComandoBase<TDados, TDto> : IRequest<Result<TDto>>, IComandoComDadosValidaveis
    where TDados : RequisicaoBase
    where TDto : class
{
    public TDados Dados { get; init; } = default!;

    public object ObterDadosParaValidacao() => Dados;
}

public abstract class ComandoCriarBase<TDados, TDto> : ComandoBase<TDados, TDto>
    where TDados : RequisicaoBase
    where TDto : class
{
}

public abstract class ComandoAtualizarBase<TDados, TDto> : ComandoBase<TDados, TDto>
    where TDados : RequisicaoBase
    where TDto : class
{
    public int Id { get; init; }
}

public abstract class ComandoExcluirBase<TDto> : IRequest<Result<TDto>>
    where TDto : class
{
    public int Id { get; init; }
}
