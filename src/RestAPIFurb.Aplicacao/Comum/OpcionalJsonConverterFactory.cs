using System.Text.Json;
using System.Text.Json.Serialization;

namespace RestAPIFurb.Aplicacao.Comum;

public sealed class OpcionalJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type tipo) =>
        tipo.IsGenericType && tipo.GetGenericTypeDefinition() == typeof(Opcional<>);

    public override JsonConverter CreateConverter(Type tipo, JsonSerializerOptions opcoes)
    {
        var tipoInterno = tipo.GetGenericArguments()[0];

        return (JsonConverter)Activator.CreateInstance(
            typeof(OpcionalJsonConverter<>).MakeGenericType(tipoInterno))!;
    }
}

internal sealed class OpcionalJsonConverter<T> : JsonConverter<Opcional<T>>
{
    public override Opcional<T> Read(ref Utf8JsonReader leitor, Type tipo, JsonSerializerOptions opcoes) =>
        Opcional<T>.De(JsonSerializer.Deserialize<T>(ref leitor, opcoes));

    public override void Write(Utf8JsonWriter escritor, Opcional<T> valor, JsonSerializerOptions opcoes)
    {
        if (valor.Definido)
        {
            JsonSerializer.Serialize(escritor, valor.Valor, opcoes);
        }
        else
        {
            escritor.WriteNullValue();
        }
    }
}
