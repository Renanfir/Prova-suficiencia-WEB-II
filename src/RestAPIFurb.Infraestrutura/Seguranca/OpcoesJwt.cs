using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace RestAPIFurb.Infraestrutura.Seguranca;

public sealed class OpcoesJwt
{
    public const string NomeSecao = "Jwt";

    public const int TamanhoMinimoChaveEmBytes = 32;

    public string Emissor { get; set; } = string.Empty;

    public string Audiencia { get; set; } = string.Empty;

    public string ChaveSecreta { get; set; } = string.Empty;

    public int MinutosExpiracao { get; set; } = 60;

    public void Validar()
    {
        if (string.IsNullOrWhiteSpace(Emissor))
        {
            throw new InvalidOperationException("Configuracao Jwt:Emissor nao informada.");
        }

        if (string.IsNullOrWhiteSpace(Audiencia))
        {
            throw new InvalidOperationException("Configuracao Jwt:Audiencia nao informada.");
        }

        if (Encoding.UTF8.GetByteCount(ChaveSecreta ?? string.Empty) < TamanhoMinimoChaveEmBytes)
        {
            throw new InvalidOperationException(
                $"Configuracao Jwt:ChaveSecreta deve ter ao menos {TamanhoMinimoChaveEmBytes} bytes.");
        }

        if (MinutosExpiracao <= 0)
        {
            throw new InvalidOperationException("Configuracao Jwt:MinutosExpiracao deve ser maior que zero.");
        }
    }

    public SymmetricSecurityKey CriarChaveDeAssinatura() =>
        new(Encoding.UTF8.GetBytes(ChaveSecreta));
}
