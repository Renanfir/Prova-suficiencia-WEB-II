using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Mapeadores;
using RestAPIFurb.Aplicacao.Equipamento.Validacoes;
using RestAPIFurb.Dominio.Repositorios;
using EquipamentoEntidade = RestAPIFurb.Dominio.Entidades.Equipamento;

namespace RestAPIFurb.Aplicacao.Equipamento.Comandos;

public sealed class ComandoCriarEquipamentoHandler(
    IEquipamentoRepositorio equipamentos,
    ITipoEquipamentoRepositorio tipos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
    : IRequestHandler<ComandoCriarEquipamento, Result<EquipamentoDto>>
{
    public async ValueTask<Result<EquipamentoDto>> Handle(
        ComandoCriarEquipamento comando,
        CancellationToken cancelamento)
    {
        var dados = comando.Dados;

        var tipoResolvido = await ValidacoesEquipamento.ResolverTipoAsync(
            tipos,
            dados.Tipo?.Id,
            dados.Tipo?.Nome,
            cancelamento);

        if (tipoResolvido.IsFailed)
        {
            return Result.Fail<EquipamentoDto>(tipoResolvido.Errors);
        }

        var nomeNormalizado = (dados.Nome ?? string.Empty).Trim();

        var duplicidade = await ValidacoesEquipamento.GarantirQueNaoHaDuplicidadeAsync(
            equipamentos,
            nomeNormalizado,
            tipoResolvido.Value,
            idIgnorado: null,
            cancelamento);

        if (duplicidade.IsFailed)
        {
            return Result.Fail<EquipamentoDto>(duplicidade.Errors);
        }

        // A entidade valida o nome no construtor: se estiver fora de 2..120
        // caracteres, ela mesma lanca a excecao que o middleware traduz para 400.
        var equipamento = new EquipamentoEntidade(nomeNormalizado, tipoResolvido.Value);

        equipamentos.Adicionar(equipamento);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MapeadorEquipamento.ParaDto(equipamento));
    }
}
