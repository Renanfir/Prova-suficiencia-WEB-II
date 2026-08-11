using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Infraestrutura.Seguranca;

public sealed class GeradorTokenJwt : IGeradorTokenJwt
{
    private readonly OpcoesJwt _opcoes;

    public GeradorTokenJwt(IOptions<OpcoesJwt> opcoes)
    {
        ArgumentNullException.ThrowIfNull(opcoes);

        _opcoes = opcoes.Value;
        _opcoes.Validar();
    }

    public TokenGerado Gerar(Usuario usuario)
    {
        ArgumentNullException.ThrowIfNull(usuario);

        var emitidoEm = DateTime.UtcNow;
        var expiraEm = emitidoEm.AddMinutes(_opcoes.MinutosExpiracao);

        var credenciais = new SigningCredentials(
            _opcoes.CriarChaveDeAssinatura(),
            SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimsJwt.Sub, usuario.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimsJwt.NomeUnico, usuario.Login),
            new(ClaimsJwt.Email, usuario.Email),
            new(ClaimsJwt.Perfil, usuario.Perfil),

            // jti da identidade unica ao token; permitiria uma futura lista de
            // revogacao sem mudar o formato do token.
            new(ClaimsJwt.IdentificadorToken, Guid.NewGuid().ToString("N")),
        };

        var token = new JwtSecurityToken(
            issuer: _opcoes.Emissor,
            audience: _opcoes.Audiencia,
            claims: claims,
            notBefore: emitidoEm,
            expires: expiraEm,
            signingCredentials: credenciais);

        var tokenCompacto = new JwtSecurityTokenHandler().WriteToken(token);

        return new TokenGerado(tokenCompacto, expiraEm);
    }
}
