using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Aplicacao.Seguranca;

public interface IGeradorTokenJwt
{
    TokenGerado Gerar(UsuarioEntidade usuario);
}

public sealed record TokenGerado(string Token, DateTime ExpiraEmUtc);
