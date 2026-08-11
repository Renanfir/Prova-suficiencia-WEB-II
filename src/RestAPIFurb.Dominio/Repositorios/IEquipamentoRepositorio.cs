using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Dominio.Repositorios;

public interface IEquipamentoRepositorio
{
    Task<IReadOnlyList<Equipamento>> ListarAsync(
        string? nome,
        int? tipoId,
        CancellationToken cancelamento = default);

    Task<Equipamento?> ObterPorIdAsync(int id, CancellationToken cancelamento = default);

    Task<bool> ExisteComNomeETipoAsync(
        string nome,
        int tipoEquipamentoId,
        int? idIgnorado = null,
        CancellationToken cancelamento = default);

    void Adicionar(Equipamento equipamento);

    void Atualizar(Equipamento equipamento);

    void Remover(Equipamento equipamento);
}
