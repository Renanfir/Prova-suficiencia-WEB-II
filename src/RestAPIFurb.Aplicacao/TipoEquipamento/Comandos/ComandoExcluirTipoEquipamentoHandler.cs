using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Dto;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Comandos;

public sealed class ComandoExcluirTipoEquipamentoHandler(
    ITipoEquipamentoRepositorio tipos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
    : IRequestHandler<ComandoExcluirTipoEquipamento, Result<MensagemSucessoDto>>
{
    public async ValueTask<Result<MensagemSucessoDto>> Handle(
        ComandoExcluirTipoEquipamento requisicao,
        CancellationToken cancelamento)
    {
        var tipo = await tipos.ObterPorIdAsync(requisicao.Id, cancelamento);

        if (tipo is null)
        {
            return Result.Fail<MensagemSucessoDto>(
                FabricaErros.TipoEquipamentoNaoEncontrado(requisicao.Id));
        }

        // Integridade referencial: a FK esta configurada com DeleteBehavior.Restrict,
        // portanto o banco tambem barraria a operacao. Verificamos antes para
        // devolver 409 com uma mensagem util em vez de um erro cru de banco.
        if (await tipos.PossuiEquipamentosVinculadosAsync(requisicao.Id, cancelamento))
        {
            return Result.Fail<MensagemSucessoDto>(FabricaErros.TipoComEquipamentosVinculados());
        }

        tipos.Remover(tipo);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MensagemSucessoDto.De(MensagemSucessoDto.TextoTipoRemovido));
    }
}
