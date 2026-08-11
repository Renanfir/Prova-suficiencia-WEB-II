using RestAPIFurb.Dominio.Excecoes;

namespace RestAPIFurb.Dominio.Entidades;

public sealed class TipoEquipamento
{
    public const int TamanhoMinimoNome = 2;

    public const int TamanhoMaximoNome = 80;

    private TipoEquipamento()
    {
    }

    public TipoEquipamento(string nome)
    {
        AlterarNome(nome);
    }

    public int Id { get; private set; }

    public string Nome { get; private set; } = string.Empty;

    public ICollection<Equipamento> Equipamentos { get; private set; } = new List<Equipamento>();

    public void AlterarNome(string? nome)
    {
        var normalizado = (nome ?? string.Empty).Trim();

        if (normalizado.Length < TamanhoMinimoNome || normalizado.Length > TamanhoMaximoNome)
        {
            throw RegraDeNegocioException.RequisicaoInvalida(
                $"O nome do tipo de equipamento deve ter entre {TamanhoMinimoNome} e {TamanhoMaximoNome} caracteres.");
        }

        Nome = normalizado;
    }

    public bool PossuiEquipamentosVinculados() => Equipamentos.Count > 0;
}
