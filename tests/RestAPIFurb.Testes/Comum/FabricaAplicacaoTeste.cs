using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Testes.Comum;

/// <summary>
/// Sobe a aplicacao inteira em memoria para os testes de integracao.
/// </summary>
public sealed class FabricaAplicacaoTeste : WebApplicationFactory<Program>
{
    /// <summary>
    /// Endereco base usado pelos clientes HTTP de teste.
    /// </summary>
    public const string EnderecoBase = "http://localhost/RestAPIFurb/";

    /// <summary>Nome do ambiente usado nos testes.</summary>
    public const string NomeAmbiente = "Testing";

    private readonly SqliteConnection _conexao;

    /// <summary>Cria a fabrica e abre a conexao que mantem o banco em memoria vivo.</summary>
    public FabricaAplicacaoTeste()
    {
        _conexao = new SqliteConnection("DataSource=:memory:");
        _conexao.Open();
    }

    /// <summary>
    /// Cria um cliente HTTP apontado para o path base da API.
    /// </summary>
    public HttpClient CriarCliente() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(EnderecoBase),
        });

    /// <summary>
    /// Substitui o provider do Entity Framework antes de a aplicacao ser construida.
    /// </summary>
    /// <param name="construtor">Construtor do host web fornecido pela fabrica.</param>
    protected override void ConfigureWebHost(IWebHostBuilder construtor)
    {
        ArgumentNullException.ThrowIfNull(construtor);

        construtor.UseEnvironment(NomeAmbiente);

        construtor.ConfigureServices(servicos =>
        {
            servicos.RemoveAll<DbContextOptions<ContextoRestApiFurb>>();
            servicos.RemoveAll<DbContextOptions>();

            servicos.AddDbContext<ContextoRestApiFurb>(opcoes => opcoes.UseSqlite(_conexao));
        });
    }

    /// <summary>Descarta o host e, por ultimo, a conexao do banco em memoria.</summary>
    /// <param name="descartando">Indica se o descarte e gerenciado.</param>
    protected override void Dispose(bool descartando)
    {
        base.Dispose(descartando);

        if (descartando)
        {
            _conexao.Dispose();
        }
    }
}
