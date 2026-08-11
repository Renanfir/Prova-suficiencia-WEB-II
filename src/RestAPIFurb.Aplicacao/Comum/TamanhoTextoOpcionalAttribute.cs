using System.ComponentModel.DataAnnotations;
using System.Globalization;

namespace RestAPIFurb.Aplicacao.Comum;

[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public sealed class TamanhoTextoOpcionalAttribute : ValidationAttribute
{
    public TamanhoTextoOpcionalAttribute(int tamanhoMinimo, int tamanhoMaximo)
    {
        TamanhoMinimo = tamanhoMinimo;
        TamanhoMaximo = tamanhoMaximo;
    }

    public int TamanhoMinimo { get; }

    public int TamanhoMaximo { get; }

    public override bool IsValid(object? valor)
    {
        // Tipo diferente do esperado: nao e responsabilidade deste atributo opinar.
        if (valor is not Opcional<string?> opcional)
        {
            return true;
        }

        if (!opcional.Definido || opcional.Valor is null)
        {
            return true;
        }

        var tamanho = opcional.Valor.Trim().Length;

        return tamanho >= TamanhoMinimo && tamanho <= TamanhoMaximo;
    }

    public override string FormatErrorMessage(string nome) =>
        string.Format(CultureInfo.CurrentCulture, ErrorMessageString, nome, TamanhoMaximo, TamanhoMinimo);
}
