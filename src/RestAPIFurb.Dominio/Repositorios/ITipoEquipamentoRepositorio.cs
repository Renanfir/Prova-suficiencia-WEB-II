using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Dominio.Repositorios;

public interface ITipoEquipamentoRepositorio
{
    Task<IReadOnlyList<TipoEquipamento>> ListarAsync(CancellationToken cancelamento = default);

    Task<TipoEquipamento?> ObterPorIdAsync(int id, CancellationToken cancelamento = default);

    Task<TipoEquipamento?> ObterPorNomeAsync(string nome, CancellationToken cancelamento = default);

    Task<bool> PossuiEquipamentosVinculadosAsync(
        int tipoEquipamentoId,
        CancellationToken cancelamento = default);

    void Adicionar(TipoEquipamento tipo);

    void Remover(TipoEquipamento tipo);
}
