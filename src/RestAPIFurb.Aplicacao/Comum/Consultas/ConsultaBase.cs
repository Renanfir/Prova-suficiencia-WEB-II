using FluentResults;
using Mediator;

namespace RestAPIFurb.Aplicacao.Comum.Consultas;

public abstract class ConsultarPorIdBase<TDto> : IRequest<Result<TDto>>
    where TDto : class
{
    public int Id { get; init; }
}

public abstract class ConsultarListaBase<TDto> : IRequest<Result<TDto>>
    where TDto : class
{
}
