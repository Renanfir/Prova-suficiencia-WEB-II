using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Infraestrutura.Repositorios;

public sealed class UnidadeDeTrabalho : IUnidadeDeTrabalho
{
    private readonly ContextoRestApiFurb _contexto;

    public UnidadeDeTrabalho(ContextoRestApiFurb contexto)
    {
        _contexto = contexto;
    }

    public Task<int> SalvarAlteracoesAsync(CancellationToken cancelamento = default) =>
        _contexto.SaveChangesAsync(cancelamento);
}
