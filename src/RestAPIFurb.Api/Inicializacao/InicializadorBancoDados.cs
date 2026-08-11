using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Aplicacao.Seguranca;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Api.Inicializacao;

public static class InicializadorBancoDados
{
    public const string LoginAdministrador = "admin";

    public const string LoginOperador = "operador";

    public const string SenhaPadraoSeed = "Furb@2026";

    public static async Task ExecutarAsync(IServiceProvider provedor, CancellationToken cancelamento = default)
    {
        // O provedor raiz nao pode resolver servicos Scoped diretamente; por isso o
        // escopo explicito para obter o DbContext.
        using var escopo = provedor.CreateScope();
        var servicos = escopo.ServiceProvider;

        var contexto = servicos.GetRequiredService<ContextoRestApiFurb>();
        var hashSenha = servicos.GetRequiredService<IServicoHashSenha>();
        var registrador = servicos.GetRequiredService<ILoggerFactory>()
                                 .CreateLogger(typeof(InicializadorBancoDados).FullName!);

        await CriarEsquemaAsync(contexto, registrador, cancelamento);
        await SemearTiposEEquipamentosAsync(contexto, registrador, cancelamento);
        await SemearUsuariosAsync(contexto, hashSenha, registrador, cancelamento);
        await SincronizarSequenciasAsync(contexto, registrador, cancelamento);
    }

    private static async Task CriarEsquemaAsync(
        ContextoRestApiFurb contexto,
        ILogger registrador,
        CancellationToken cancelamento)
    {
        if (contexto.Database.IsNpgsql())
        {
            registrador.LogInformation("Aplicando migrations do Entity Framework no PostgreSQL...");
            await contexto.Database.MigrateAsync(cancelamento);

            return;
        }

        registrador.LogInformation("Provider nao relacional/Npgsql detectado: criando schema a partir do modelo.");
        await contexto.Database.EnsureCreatedAsync(cancelamento);
    }

    private static async Task SemearTiposEEquipamentosAsync(
        ContextoRestApiFurb contexto,
        ILogger registrador,
        CancellationToken cancelamento)
    {
        if (await contexto.TiposEquipamento.AnyAsync(cancelamento))
        {
            return;
        }

        registrador.LogInformation("Inserindo a carga inicial de tipos e equipamentos do enunciado.");

        // "audiovisual" em minusculas de proposito: e exatamente como aparece no
        // enunciado, e o JSON de resposta precisa bater 1:1 com o PDF.
        var computador = new TipoEquipamento("Computador");
        var audiovisual = new TipoEquipamento("audiovisual");
        var impressora = new TipoEquipamento("Impressora");

        contexto.TiposEquipamento.AddRange(computador, audiovisual, impressora);
        await contexto.SaveChangesAsync(cancelamento);

        // Um SaveChanges por equipamento garante a ordem de geracao dos ids
        // (1, 2, 3) sem precisar informar chaves explicitamente. Assim o POST de
        // exemplo do enunciado ("Imp HP") recebe o id 4, como no PDF.
        await InserirEquipamentoAsync(contexto, "Notebook Dell", computador, cancelamento);
        await InserirEquipamentoAsync(contexto, "Projetor Epson", audiovisual, cancelamento);
        await InserirEquipamentoAsync(contexto, "Notebook Lenovo", computador, cancelamento);
    }

    private static async Task InserirEquipamentoAsync(
        ContextoRestApiFurb contexto,
        string nome,
        TipoEquipamento tipo,
        CancellationToken cancelamento)
    {
        contexto.Equipamentos.Add(new Equipamento(nome, tipo));
        await contexto.SaveChangesAsync(cancelamento);
    }

    private static async Task SemearUsuariosAsync(
        ContextoRestApiFurb contexto,
        IServicoHashSenha hashSenha,
        ILogger registrador,
        CancellationToken cancelamento)
    {
        if (await contexto.Usuarios.AnyAsync(cancelamento))
        {
            return;
        }

        registrador.LogInformation("Inserindo usuarios padrao (administrador e operador).");

        var senhaEmHash = hashSenha.GerarHash(SenhaPadraoSeed);

        contexto.Usuarios.Add(new Usuario(
            "Administrador",
            "admin@furb.br",
            LoginAdministrador,
            senhaEmHash,
            PerfisUsuario.Administrador));

        // O segundo usuario existe para demonstrar o 403: ele autentica normalmente,
        // cria e altera equipamentos, mas nao pode remover.
        contexto.Usuarios.Add(new Usuario(
            "Operador",
            "operador@furb.br",
            LoginOperador,
            senhaEmHash,
            PerfisUsuario.Operador));

        await contexto.SaveChangesAsync(cancelamento);
    }

    private static async Task SincronizarSequenciasAsync(
        ContextoRestApiFurb contexto,
        ILogger registrador,
        CancellationToken cancelamento)
    {
        if (!contexto.Database.IsNpgsql())
        {
            return;
        }

        // Armadilha classica do PostgreSQL: se algum dia o seed (ou uma carga manual)
        // inserir ids explicitos, a sequence de identity continua no valor antigo e o
        // proximo INSERT falha com violacao de chave primaria. O setval realinha a
        // sequence com o maior id existente. E idempotente e barato, entao roda sempre.
        var tabelas = new[] { "equipamentos", "tipos_equipamento", "usuarios" };

        foreach (var tabela in tabelas)
        {
            var comando =
                $"SELECT setval(pg_get_serial_sequence('{tabela}', 'id'), " +
                $"COALESCE((SELECT MAX(id) FROM {tabela}), 1));";

            await contexto.Database.ExecuteSqlRawAsync(comando, cancelamento);
        }

        registrador.LogInformation("Sequences de identity sincronizadas com o maior id de cada tabela.");
    }
}
