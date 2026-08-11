using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;
using RestAPIFurb.Infraestrutura.Repositorios;
using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;
using UsuarioEntidade = RestAPIFurb.Dominio.Entidades.Usuario;

namespace RestAPIFurb.Testes.Comum;

/// <summary>
/// Monta, para um teste de handler, o mesmo trio que a aplicacao injeta em producao:
/// contexto do EF Core, repositorios (DAO) e unidade de trabalho - aqui sobre SQLite
/// em memoria. Os repositorios sao os <b>reais</b>: o teste exercita a consulta
/// traduzida em SQL, os indices unicos e a chave estrangeira, e nao um dicionario.
/// </summary>
public sealed class AjudanteBancoEmMemoria : IDisposable
{
    private readonly SqliteConnection _conexao;
    private readonly ContextoRestApiFurb _contexto;

    /// <summary>Abre a conexao, cria o schema pelo modelo e instancia os repositorios.</summary>
    public AjudanteBancoEmMemoria()
    {
        // A conexao precisa ficar aberta: o banco :memory: do SQLite existe apenas
        // enquanto alguem estiver conectado a ele.
        _conexao = new SqliteConnection("DataSource=:memory:");
        _conexao.Open();

        var opcoes = new DbContextOptionsBuilder<ContextoRestApiFurb>()
            .UseSqlite(_conexao)
            .Options;

        _contexto = new ContextoRestApiFurb(opcoes);
        _contexto.Database.EnsureCreated();

        Equipamentos = new EquipamentoRepositorio(_contexto);
        Tipos = new TipoEquipamentoRepositorio(_contexto);
        Usuarios = new UsuarioRepositorio(_contexto);
        UnidadeDeTrabalho = new UnidadeDeTrabalho(_contexto);
    }

    /// <summary>DAO de equipamentos.</summary>
    public IEquipamentoRepositorio Equipamentos { get; }

    /// <summary>DAO de tipos de equipamento.</summary>
    public ITipoEquipamentoRepositorio Tipos { get; }

    /// <summary>DAO de usuarios.</summary>
    public IUsuarioRepositorio Usuarios { get; }

    /// <summary>Limite transacional usado pelos handlers.</summary>
    public IUnidadeDeTrabalho UnidadeDeTrabalho { get; }

    /// <summary>Insere um tipo de equipamento e devolve a entidade persistida.</summary>
    /// <param name="nome">Nome do tipo.</param>
    public TipoEquipamentoEntidade InserirTipo(string nome)
    {
        var tipo = new TipoEquipamentoEntidade(nome);

        _contexto.TiposEquipamento.Add(tipo);
        _contexto.SaveChanges();

        return tipo;
    }

    /// <summary>Insere um equipamento e devolve a entidade persistida.</summary>
    /// <param name="nome">Nome do equipamento.</param>
    /// <param name="tipo">Tipo ja persistido.</param>
    public EquipamentoEntidade InserirEquipamento(string nome, TipoEquipamentoEntidade tipo)
    {
        var equipamento = new EquipamentoEntidade(nome, tipo);

        _contexto.Equipamentos.Add(equipamento);
        _contexto.SaveChanges();

        return equipamento;
    }

    /// <summary>Insere um usuario e devolve a entidade persistida.</summary>
    /// <param name="login">Login de acesso.</param>
    /// <param name="senhaHash">Hash da senha, ja gerado.</param>
    /// <param name="perfil">Perfil de acesso.</param>
    public UsuarioEntidade InserirUsuario(string login, string senhaHash, string perfil)
    {
        var usuario = new UsuarioEntidade(
            "Usuario de teste",
            $"{login}@furb.br",
            login,
            senhaHash,
            perfil);

        _contexto.Usuarios.Add(usuario);
        _contexto.SaveChanges();

        return usuario;
    }

    /// <summary>
    /// Le um equipamento diretamente pelo contexto, sem passar pelo repositorio, para
    /// conferir o que ficou de fato gravado.
    /// </summary>
    /// <param name="id">Identificador procurado.</param>
    public EquipamentoEntidade? LerEquipamentoGravado(int id) =>
        _contexto.Equipamentos
                 .AsNoTracking()
                 .Include(equipamento => equipamento.Tipo)
                 .FirstOrDefault(equipamento => equipamento.Id == id);

    /// <summary>Descarta o contexto e, por ultimo, a conexao do banco em memoria.</summary>
    public void Dispose()
    {
        _contexto.Dispose();
        _conexao.Dispose();
    }
}
