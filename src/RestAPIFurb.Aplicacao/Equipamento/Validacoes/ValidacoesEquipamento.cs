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
        // 1) id informado: precisa existir, senao 404.
        if (id is > 0)
        {
            var existentePorId = await tipos.ObterPorIdAsync(id.Value, cancelamento);

            if (existentePorId is null)
            {
                return Result.Fail<TipoEquipamentoEntidade>(FabricaErros.TipoEquipamentoNaoEncontrado());
            }

            return Result.Ok(existentePorId);
        }

        // 2) somente nome: reaproveita o tipo existente (case-insensitive) ou cria.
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

        // 3) nem id nem nome: o cliente nao identificou o tipo.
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
