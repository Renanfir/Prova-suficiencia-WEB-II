using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Infraestrutura.Seguranca;

namespace RestAPIFurb.Api.Configuracoes;

public static class ConfiguracaoAutenticacao
{
    public static IServiceCollection AdicionarAutenticacaoJwt(
        this IServiceCollection servicos,
        IConfiguration configuracao)
    {
        var secao = configuracao.GetSection(OpcoesJwt.NomeSecao);

        // Disponibiliza as opcoes para o gerador de token via IOptions<OpcoesJwt>.
        servicos.Configure<OpcoesJwt>(secao);

        // A mesma configuracao e lida agora, de forma direta, porque o middleware de
        // autenticacao precisa da chave antes de o container estar pronto.
        var opcoes = secao.Get<OpcoesJwt>() ?? new OpcoesJwt();
        opcoes.Validar();

        servicos.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(parametros =>
                {
                    // Em desenvolvimento a API roda em HTTP simples.
                    parametros.RequireHttpsMetadata = false;
                    parametros.SaveToken = true;

                    // Mantem os nomes das claims exatamente como foram emitidos
                    // ("sub", "role", "unique_name") em vez de traduzi-los para as
                    // URIs longas do WS-Federation.
                    parametros.MapInboundClaims = false;

                    parametros.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = opcoes.Emissor,

                        ValidateAudience = true,
                        ValidAudience = opcoes.Audiencia,

                        ValidateLifetime = true,

                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = opcoes.CriarChaveDeAssinatura(),

                        // Sem tolerancia de relogio: um token expirado e recusado no
                        // segundo seguinte a expiracao (o padrao seria 5 minutos).
                        ClockSkew = TimeSpan.Zero,

                        NameClaimType = ClaimsJwt.NomeUnico,
                        RoleClaimType = ClaimsJwt.Perfil,
                    };

                    // Sem estes eventos o ASP.NET Core devolveria 401/403 com corpo
                    // vazio. Aqui a resposta segue o mesmo ProblemDetails do resto da API.
                    parametros.Events = new JwtBearerEvents
                    {
                        OnChallenge = async contexto =>
                        {
                            contexto.HandleResponse();

                            var problema = FabricaProblemas.Criar(
                                contexto.HttpContext,
                                StatusCodes.Status401Unauthorized,
                                "Nao autenticado",
                                "Token JWT ausente, invalido ou expirado. "
                                + "Autentique-se em POST /auth/login e reenvie o header "
                                + "Authorization: Bearer <token>.");

                            await FabricaProblemas.EscreverAsync(contexto.HttpContext, problema);
                        },

                        OnForbidden = async contexto =>
                        {
                            var problema = FabricaProblemas.Criar(
                                contexto.HttpContext,
                                StatusCodes.Status403Forbidden,
                                "Acesso negado",
                                "O token e valido, mas o perfil do usuario nao permite esta operacao.");

                            await FabricaProblemas.EscreverAsync(contexto.HttpContext, problema);
                        },
                    };
                });

        servicos.AddAuthorization();

        return servicos;
    }
}
