namespace RestAPIFurb.Dominio.Repositorios;

public interface IUnidadeDeTrabalho
{
    Task<int> SalvarAlteracoesAsync(CancellationToken cancelamento = default);
}
