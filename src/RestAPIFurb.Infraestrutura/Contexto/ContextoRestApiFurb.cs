using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Infraestrutura.Contexto;

public sealed class ContextoRestApiFurb : DbContext
{
    public ContextoRestApiFurb(DbContextOptions<ContextoRestApiFurb> opcoes)
        : base(opcoes)
    {
    }

    public DbSet<Equipamento> Equipamentos => Set<Equipamento>();

    public DbSet<TipoEquipamento> TiposEquipamento => Set<TipoEquipamento>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder construtor)
    {
        construtor.ApplyConfigurationsFromAssembly(typeof(ContextoRestApiFurb).Assembly);

        base.OnModelCreating(construtor);
    }
}
