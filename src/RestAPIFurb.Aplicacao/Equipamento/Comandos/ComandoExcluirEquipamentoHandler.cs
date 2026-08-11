using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Equipamento.Comandos;

public sealed class ComandoExcluirEquipamentoHandler(
    IEquipamentoRepositorio equipamentos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
    : IRequestHandler<ComandoExcluirEquipamento, Result<MensagemSucessoDto>>
{
    public async ValueTask<Result<MensagemSucessoDto>> Handle(
        ComandoExcluirEquipamento comando,
        CancellationToken cancelamento)
    {
        var equipamento = await equipamentos.ObterPorIdAsync(comando.Id, cancelamento);

        if (equipamento is null)
        {
            return Result.Fail<MensagemSucessoDto>(FabricaErros.EquipamentoNaoEncontrado(comando.Id));
        }

        // Remocao fisica (DELETE no banco). O enunciado nao pede soft delete e o
        // projeto e academico e isolado, entao o registro realmente sai da tabela.
        equipamentos.Remover(equipamento);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MensagemSucessoDto.De(MensagemSucessoDto.TextoEquipamentoRemovido));
    }
}
