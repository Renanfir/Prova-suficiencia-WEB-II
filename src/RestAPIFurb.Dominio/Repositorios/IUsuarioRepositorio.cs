using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Dominio.Repositorios;

public interface IUsuarioRepositorio
{
    Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken cancelamento = default);

    Task<Usuario?> ObterPorIdAsync(int id, CancellationToken cancelamento = default);

    Task<bool> ExisteComLoginOuEmailAsync(
        string login,
        string email,
        CancellationToken cancelamento = default);

    void Adicionar(Usuario usuario);
}
