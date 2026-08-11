namespace RestAPIFurb.Dominio.Excecoes;

public sealed class RecursoNaoEncontradoException : Exception
{
    private RecursoNaoEncontradoException(string mensagem)
        : base(mensagem)
    {
    }

    public static RecursoNaoEncontradoException ParaEquipamento(int id) =>
        new($"Equipamento com id {id} nao encontrado.");

    public static RecursoNaoEncontradoException ParaTipoEquipamento() =>
        new("Tipo de equipamento nao encontrado.");

    public static RecursoNaoEncontradoException ParaTipoEquipamento(int id) =>
        new($"Tipo de equipamento com id {id} nao encontrado.");

    public static RecursoNaoEncontradoException ParaUsuario(int id) =>
        new($"Usuario com id {id} nao encontrado.");
}
