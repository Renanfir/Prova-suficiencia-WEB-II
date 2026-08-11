using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestAPIFurb.Dominio.Entidades;

namespace RestAPIFurb.Infraestrutura.Configuracoes;

public sealed class UsuarioConfiguracao : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> construtor)
    {
        // A check constraint replica no banco a validacao de perfil que existe no
        // DTO ([RegularExpression]) e na entidade (ExigirPerfil). Requisito 6: a
        // mesma regra em tres camadas.
        construtor.ToTable(
            "usuarios",
            tabela => tabela.HasCheckConstraint(
                "ck_usuarios_perfil",
                "perfil IN ('ADMINISTRADOR', 'OPERADOR')"));

        construtor.HasKey(u => u.Id).HasName("pk_usuarios");

        construtor.Property(u => u.Id)
                  .HasColumnName("id")
                  .ValueGeneratedOnAdd();

        construtor.Property(u => u.Nome)
                  .HasColumnName("nome")
                  .HasMaxLength(Usuario.TamanhoMaximoNome)
                  .IsRequired();

        construtor.Property(u => u.Email)
                  .HasColumnName("email")
                  .HasMaxLength(Usuario.TamanhoMaximoEmail)
                  .IsRequired();

        construtor.Property(u => u.Login)
                  .HasColumnName("login")
                  .HasMaxLength(Usuario.TamanhoMaximoLogin)
                  .IsRequired();

        construtor.Property(u => u.SenhaHash)
                  .HasColumnName("senha_hash")
                  .HasMaxLength(Usuario.TamanhoMaximoSenhaHash)
                  .IsRequired();

        construtor.Property(u => u.Perfil)
                  .HasColumnName("perfil")
                  .HasMaxLength(20)
                  .IsRequired();

        construtor.Property(u => u.DataCriacao)
                  .HasColumnName("data_criacao")
                  .IsRequired();

        construtor.HasIndex(u => u.Email)
                  .IsUnique()
                  .HasDatabaseName("uk_usuarios_email");

        construtor.HasIndex(u => u.Login)
                  .IsUnique()
                  .HasDatabaseName("uk_usuarios_login");
    }
}
