using FluentResults;
using Mediator;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Mapeadores;
using RestAPIFurb.Dominio.Repositorios;
using TipoEquipamentoEntidade = RestAPIFurb.Dominio.Entidades.TipoEquipamento;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Comandos;

public sealed class ComandoCriarTipoEquipamentoHandler(
    ITipoEquipamentoRepositorio tipos,
    IUnidadeDeTrabalho unidadeDeTrabalho)
    : IRequestHandler<ComandoCriarTipoEquipamento, Result<TipoEquipamentoDto>>
{
    public async ValueTask<Result<TipoEquipamentoDto>> Handle(
        ComandoCriarTipoEquipamento requisicao,
        CancellationToken cancelamento)
    {
        var nomeNormalizado = (requisicao.Dados.Nome ?? string.Empty).Trim();

        // Unicidade validada aqui (comparacao case-insensitive) e tambem garantida
        // pelo indice unico uk_tipos_equipamento_nome no banco. A verificacao previa
        // devolve uma mensagem clara; o indice e a rede de seguranca contra corrida.
        var jaExiste = await tipos.ObterPorNomeAsync(nomeNormalizado, cancelamento) is not null;

        if (jaExiste)
        {
            return Result.Fail<TipoEquipamentoDto>(
                FabricaErros.TipoEquipamentoDuplicado(nomeNormalizado));
        }

        var tipo = new TipoEquipamentoEntidade(nomeNormalizado);

        tipos.Adicionar(tipo);
        await unidadeDeTrabalho.SalvarAlteracoesAsync(cancelamento);

        return Result.Ok(MapeadorTipoEquipamento.ParaDto(tipo));
    }
}
