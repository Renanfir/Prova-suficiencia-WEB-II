namespace RestAPIFurb.Aplicacao.Comum;

public readonly struct Opcional<T>
{
    private Opcional(T? valor, bool definido)
    {
        Valor = valor;
        Definido = definido;
    }

    public bool Definido { get; }

    public T? Valor { get; }

    public static Opcional<T> De(T? valor) => new(valor, definido: true);

    public static Opcional<T> NaoInformado => default;

    public bool TentarObter(out T? valor)
    {
        valor = Valor;
        return Definido;
    }

    public override string ToString() =>
        Definido ? $"Definido({Valor?.ToString() ?? "null"})" : "NaoInformado";
}
