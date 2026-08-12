using FluentResults;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Dominio.Repositorios;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Validacoes;

public static class ValidacoesEquipamento
{
    public const string MensagemRemocaoProibida = "Nao e permitido remover atributos do equipamento.";

    public const string MensagemPutVazio = "Informe ao menos um campo para atualizacao.";

    public const string MensagemTipoNaoIdentificado = "Informe o id ou o nome do tipo do equipamento.";

    public static async Task<Result<TipoEquipamentoEntidade>> ResolverTipoAsync(
        ITipoEquipamentoRepositorio tipos,
        int? id,
        string? nome,
        CancellationToken cancelamento)
    {
        // 1) id informado e existente: o id e a identidade do tipo, entao tem
        //    precedencia e o nome do corpo e ignorado. Aceitar o nome aqui
        //    permitiria "renomear" um tipo por acidente, pelo cadastro de um
        //    equipamento - que nao e o recurso responsavel por isso.
        if (id is > 0)
        {
            var existentePorId = await tipos.ObterPorIdAsync(id.Value, cancelamento);

            if (existentePorId is not null)
            {
                return Result.Ok(existentePorId);
            }

            // Id inexistente nao interrompe a requisicao: cai no ramo 2 e o tipo e
            // criado a partir do nome. Sem nome, o ramo 3 devolve 400.
        }

        // 2) sem id utilizavel, mas com nome: reaproveita o tipo existente
        //    (comparacao sem diferenciar caixa) ou cria um novo.
        //    Reaproveitar nao e economia, e obrigacao: criar um homonimo violaria o
        //    indice unico uk_tipos_equipamento_nome e a requisicao morreria em 409.
        if (!string.IsNullOrWhiteSpace(nome))
        {
            var existentePorNome = await tipos.ObterPorNomeAsync(nome.Trim(), cancelamento);

            if (existentePorNome is not null)
            {
                return Result.Ok(existentePorNome);
            }

            var novoTipo = new TipoEquipamentoEntidade(nome);
            tipos.Adicionar(novoTipo);

            return Result.Ok(novoTipo);
        }

        // 3) nada utilizavel: nem um id que exista, nem um nome com que criar o tipo.
        return Result.Fail<TipoEquipamentoEntidade>(
            FabricaErros.RequisicaoInvalida(MensagemTipoNaoIdentificado));
    }

    public static async Task<Result> GarantirQueNaoHaDuplicidadeAsync(
        IEquipamentoRepositorio equipamentos,
        string nome,
        TipoEquipamentoEntidade? tipo,
        int? idIgnorado,
        CancellationToken cancelamento)
    {
        // Tipo recem-criado (Id == 0) nao pode ter equipamentos ainda, entao a
        // consulta seria desnecessaria - e, pior, compararia com a chave 0.
        if (tipo is null || tipo.Id <= 0)
        {
            return Result.Ok();
        }

        var jaExiste = await equipamentos.ExisteComNomeETipoAsync(nome, tipo.Id, idIgnorado, cancelamento);

        return jaExiste
            ? Result.Fail(FabricaErros.EquipamentoDuplicado(nome, tipo.Nome))
            : Result.Ok();
    }
}
