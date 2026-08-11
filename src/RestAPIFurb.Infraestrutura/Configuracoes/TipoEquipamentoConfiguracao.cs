using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Infraestrutura.Configuracoes;

public sealed class TipoEquipamentoConfiguracao : IEntityTypeConfiguration<TipoEquipamento>
{
    public void Configure(EntityTypeBuilder<TipoEquipamento> construtor)
    {
        construtor.ToTable("tipos_equipamento");
        construtor.HasKey(t => t.Id).HasName("pk_tipos_equipamento");

        construtor.Property(t => t.Id)
                  .HasColumnName("id")
                  .ValueGeneratedOnAdd();

        construtor.Property(t => t.Nome)
                  .HasColumnName("nome")
                  .HasMaxLength(TipoEquipamento.TamanhoMaximoNome)
                  .IsRequired();

        // Unicidade do nome do tipo (regra de negocio 3). O indice unico e a
        // garantia final: mesmo com duas requisicoes simultaneas, o banco recusa a
        // segunda insercao e o middleware traduz o erro para HTTP 409.
        construtor.HasIndex(t => t.Nome)
                  .IsUnique()
                  .HasDatabaseName("uk_tipos_equipamento_nome");
    }
}
