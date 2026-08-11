using RestAPIFurb.Aplicacao.Usuario.Dto;
using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Aplicacao.Usuario.Mapeadores;

public static class MapeadorUsuario
{
    public static UsuarioDto ParaDto(UsuarioEntidade usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        return new UsuarioDto
        {
            Id = usuario.Id,
            Nome = usuario.Nome,
            Login = usuario.Login,
            Email = usuario.Email,
            Perfil = usuario.Perfil,
        };
    }
}
