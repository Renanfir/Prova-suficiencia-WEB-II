using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Dominio.Entidades;

public sealed class Equipamento
{
    public const int TamanhoMinimoNome = 2;

    public const int TamanhoMaximoNome = 120;

    private Equipamento()
    {
    }

    public Equipamento(string? nome, TipoEquipamento tipo)
    {
        AlterarNome(nome);
        AlterarTipo(tipo);

        // Sempre em UTC: a coluna e timestamptz e o Npgsql exige DateTimeKind.Utc.
        DataCriacao = DateTime.UtcNow;
    }

    public int Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public int TipoEquipamentoId { get; private set; }

    public TipoEquipamento? Tipo { get; private set; }

    public DateTime DataCriacao { get; private set; }

    public DateTime? DataAtualizacao { get; private set; }

    public void AlterarNome(string? nome)
    {
        var normalizado = (nome ?? string.Empty).Trim();

        if (normalizado.Length < TamanhoMinimoNome || normalizado.Length > TamanhoMaximoNome)
        {
            throw RegraDeNegocioException.RequisicaoInvalida(
                $"O nome do equipamento deve ter entre {TamanhoMinimoNome} e {TamanhoMaximoNome} caracteres.");
        }

        Nome = normalizado;
    }

    public void AlterarTipo(TipoEquipamento? tipo)
    {
        if (tipo is null)
        {
            throw RegraDeNegocioException.RequisicaoInvalida("O tipo do equipamento e obrigatorio.");
        }

        Tipo = tipo;

        // A FK e atribuida explicitamente para o caso de o tipo ja existir no banco.
        // Quando o tipo e novo (Id == 0), quem resolve a FK e o EF, pelo grafo de
        // navegacao, no momento do SaveChanges.
        TipoEquipamentoId = tipo.Id;
    }

    public void RegistrarAtualizacao() => DataAtualizacao = DateTime.UtcNow;
}
