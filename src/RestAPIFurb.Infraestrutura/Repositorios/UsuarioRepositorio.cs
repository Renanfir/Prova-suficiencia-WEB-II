using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Infraestrutura.Repositorios;

public sealed class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly ContextoRestApiFurb _contexto;

    public UsuarioRepositorio(ContextoRestApiFurb contexto)
    {
        _contexto = contexto;
    }

    public async Task<Usuario?> ObterPorLoginAsync(string login, CancellationToken cancelamento = default)
    {
        var alvo = (login ?? string.Empty).Trim().ToLowerInvariant();

        return await _contexto.Usuarios
                              .AsNoTracking()
                              .FirstOrDefaultAsync(usuario => usuario.Login.ToLower() == alvo, cancelamento);
    }

    public async Task<Usuario?> ObterPorIdAsync(int id, CancellationToken cancelamento = default) =>
        await _contexto.Usuarios
                       .AsNoTracking()
                       .FirstOrDefaultAsync(usuario => usuario.Id == id, cancelamento);

    public async Task<bool> ExisteComLoginOuEmailAsync(
        string login,
        string email,
        CancellationToken cancelamento = default)
    {
        var loginAlvo = (login ?? string.Empty).Trim().ToLowerInvariant();
        var emailAlvo = (email ?? string.Empty).Trim().ToLowerInvariant();

        return await _contexto.Usuarios
                              .AsNoTracking()
                              .AnyAsync(
                                  usuario => usuario.Login.ToLower() == loginAlvo
                                             || usuario.Email.ToLower() == emailAlvo,
                                  cancelamento);
    }

    public void Adicionar(Usuario usuario) => _contexto.Usuarios.Add(usuario);
}
