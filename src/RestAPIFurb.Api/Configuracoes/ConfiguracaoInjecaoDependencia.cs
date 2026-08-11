using Mediator;
using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Aplicacao.Comum.Behaviors;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;
using RestAPIFurb.Infraestrutura.Repositorios;
using RestAPIFurb.Infraestrutura.Seguranca;

namespace RestAPIFurb.Api.Configuracoes;

public static class ConfiguracaoInjecaoDependencia
{
    public const string NomeStringConexao = "PostgreSql";

    public const string NamespaceMediador = "RestAPIFurb.Mediador";

    public static IServiceCollection AdicionarInjecaoDependencia(
        this IServiceCollection servicos,
        IConfiguration configuracao)
    {
        var stringConexao = configuracao.GetConnectionString(NomeStringConexao)
                            ?? throw new InvalidOperationException(
                                $"String de conexao '{NomeStringConexao}' nao configurada. " +
                                "Confira o appsettings.json ou a variavel de ambiente " +
                                "ConnectionStrings__PostgreSql.");

        // AddDbContext registra o contexto com tempo de vida Scoped: um contexto (e
        // portanto uma unidade de trabalho) por requisicao HTTP.
        servicos.AddDbContext<ContextoRestApiFurb>(opcoes => opcoes.UseNpgsql(stringConexao));

        // Repositorios: papel de DAO (requisito 5).
        servicos.AddScoped<IEquipamentoRepositorio, EquipamentoRepositorio>();
        servicos.AddScoped<ITipoEquipamentoRepositorio, TipoEquipamentoRepositorio>();
        servicos.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
        servicos.AddScoped<IUnidadeDeTrabalho, UnidadeDeTrabalho>();

        // Casos de uso: um comando ou uma consulta por caso, com o handler
        // correspondente. Nao existe mais nenhum servico de aplicacao registrado.
        servicos.AdicionarMediador();

        // Seguranca: sem estado por requisicao, podem ser singletons.
        servicos.AddSingleton<IServicoHashSenha, ServicoHashSenha>();
        servicos.AddSingleton<IGeradorTokenJwt, GeradorTokenJwt>();

        return servicos;
    }

    private static IServiceCollection AdicionarMediador(this IServiceCollection servicos)
    {
        servicos.AddMediator((MediatorOptions opcoes) =>
        {
            opcoes.Namespace = NamespaceMediador;

            // Acompanha o tempo de vida do contexto do EF Core e da unidade de trabalho.
            opcoes.ServiceLifetime = ServiceLifetime.Scoped;
        });

        // A ordem de registro e a ordem de execucao: do mais externo para o mais interno.
        servicos.AddScoped(typeof(IPipelineBehavior<,>), typeof(RegistroLogBehavior<,>));
        servicos.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidacaoDataAnnotationsBehavior<,>));

        return servicos;
    }
}
