namespace RestAPIFurb.Aplicacao.Comum.Erros;

public static class FabricaErros
{
    public static EntidadeNaoExiste EquipamentoNaoEncontrado(int id) =>
        new($"Equipamento com id {id} nao encontrado.");

    public static EntidadeNaoExiste TipoEquipamentoNaoEncontrado() =>
        new("Tipo de equipamento nao encontrado.");

    public static EntidadeNaoExiste TipoEquipamentoNaoEncontrado(int id) =>
        new($"Tipo de equipamento com id {id} nao encontrado.");

    public static EntidadeNaoExiste UsuarioNaoEncontrado(int id) =>
        new($"Usuario com id {id} nao encontrado.");

    public static Conflito EquipamentoDuplicado(string nome, string nomeTipo) =>
        new($"Ja existe um equipamento chamado '{nome}' no tipo '{nomeTipo}'.");

    public static Conflito TipoEquipamentoDuplicado(string nome) =>
        new($"Ja existe um tipo de equipamento chamado '{nome}'.");

    public static Conflito TipoComEquipamentosVinculados() =>
        new("Nao e possivel remover um tipo com equipamentos vinculados.");

    public static Conflito UsuarioDuplicado() =>
        new("Ja existe um usuario com o login ou o e-mail informado.");

    public static CredenciaisInvalidas CredenciaisInvalidas() =>
        new(Dominio.Excecoes.CredenciaisInvalidasException.MensagemPadrao);

    public static RequisicaoInvalida RequisicaoInvalida(string mensagem) =>
        new(mensagem);
}
