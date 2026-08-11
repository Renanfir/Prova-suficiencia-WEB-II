using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Equipamento.Dto;
using RestAPIFurb.Aplicacao.Equipamento.Mapeadores;
using RestAPIFurb.Aplicacao.Equipamento.Validacoes;
using RestAPIFurb.Dominio.Repositorios;

namespace RestAPIFurb.Aplicacao.Equipamento.Comandos;

public sealed class ComandoAtualizarEquipamentoHandler(
    IEquipamentoRepositorio equipamentos,
    ITipoEquipamentoRepositorio tipos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
    : IRequestHandler<ComandoAtualizarEquipamento, Result<EquipamentoDto>>
{
    public async ValueTask<Result<EquipamentoDto>> Handle(
        ComandoAtualizarEquipamento comando,
        CancellationToken cancelamento)
    {
        var equipamento = await equipamentos.ObterPorIdAsync(comando.Id, cancelamento);

        if (equipamento is null)
        {
            return Result.Fail<EquipamentoDto>(FabricaErros.EquipamentoNaoEncontrado(comando.Id));
        }

        var dados = comando.Dados;

        if (dados.NenhumCampoInformado)
        {
            return Result.Fail<EquipamentoDto>(
                FabricaErros.RequisicaoInvalida(ValidacoesEquipamento.MensagemPutVazio));
        }

        // ---- merge do PUT parcial -------------------------------------------
        // Para cada campo: se veio no JSON, aplica; se nao veio, mantem intacto.
        if (dados.Nome.Definido)
        {
            if (dados.Nome.Valor is null)
            {
                return Result.Fail<EquipamentoDto>(
                    FabricaErros.RequisicaoInvalida(ValidacoesEquipamento.MensagemRemocaoProibida));
            }

            // A invariante do nome continua na entidade: ela lanca
            // RegraDeNegocioException, que o middleware traduz para 400.
            equipamento.AlterarNome(dados.Nome.Valor);
        }

        if (dados.Tipo.Definido)
        {
            var tipoInformado = dados.Tipo.Valor;

            if (tipoInformado is null)
            {
                return Result.Fail<EquipamentoDto>(
                    FabricaErros.RequisicaoInvalida(ValidacoesEquipamento.MensagemRemocaoProibida));
            }

            var tipoResolvido = await ValidacoesEquipamento.ResolverTipoAsync(
                tipos,
                tipoInformado.Id,
                tipoInformado.Nome,
                cancelamento);

            if (tipoResolvido.IsFailed)
            {
                return Result.Fail<EquipamentoDto>(tipoResolvido.Errors);
            }

            equipamento.AlterarTipo(tipoResolvido.Value);
        }
        // ---------------------------------------------------------------------

        var duplicidade = await ValidacoesEquipamento.GarantirQueNaoHaDuplicidadeAsync(
            equipamentos,
            equipamento.Nome,
            equipamento.Tipo,
            idIgnorado: equipamento.Id,
            cancelamento);

        if (duplicidade.IsFailed)
        {
            return Result.Fail<EquipamentoDto>(duplicidade.Errors);
        }

        equipamento.RegistrarAtualizacao();
        equipamentos.Atualizar(equipamento);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MapeadorEquipamento.ParaDto(equipamento));
    }
}
