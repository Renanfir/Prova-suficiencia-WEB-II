using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Infraestrutura.Configuracoes;

public sealed class EquipamentoConfiguracao : IEntityTypeConfiguration<Equipamento>
{
    public void Configure(EntityTypeBuilder<Equipamento> construtor)
    {
        construtor.ToTable("equipamentos");
        construtor.HasKey(e => e.Id).HasName("pk_equipamentos");

        construtor.Property(e => e.Id)
                  .HasColumnName("id")
                  .ValueGeneratedOnAdd();

        construtor.Property(e => e.Nome)
                  .HasColumnName("nome")
                  .HasMaxLength(Equipamento.TamanhoMaximoNome)
                  .IsRequired();

        construtor.Property(e => e.TipoEquipamentoId)
                  .HasColumnName("tipo_equipamento_id")
                  .IsRequired();

        // DateTime mapeado pelo Npgsql para "timestamp with time zone" (timestamptz),
        // motivo pelo qual a entidade grava sempre DateTime.UtcNow.
        construtor.Property(e => e.DataCriacao)
                  .HasColumnName("data_criacao")
                  .IsRequired();

        construtor.Property(e => e.DataAtualizacao)
                  .HasColumnName("data_atualizacao");

        // Relacionamento N:1 com tipos_equipamento.
        // Restrict: tentar apagar um tipo que ainda tem equipamentos falha no banco.
        // Isso sustenta o HTTP 409 da regra de negocio 4 mesmo que alguem apague o
        // registro por fora da API.
        construtor.HasOne(e => e.Tipo)
                  .WithMany(t => t.Equipamentos)
                  .HasForeignKey(e => e.TipoEquipamentoId)
                  .HasConstraintName("fk_equipamentos_tipos_equipamento")
                  .OnDelete(DeleteBehavior.Restrict);

        // Indice de apoio ao filtro opcional por nome (GET /equipamentos?nome=).
        construtor.HasIndex(e => e.Nome)
                  .HasDatabaseName("ix_equipamentos_nome");

        // Indice composto: alem de acelerar a checagem de duplicidade, documenta no
        // schema a regra "nome + tipo identificam um equipamento".
        construtor.HasIndex(e => new { e.Nome, e.TipoEquipamentoId })
                  .HasDatabaseName("ix_equipamentos_nome_tipo");
    }
}
