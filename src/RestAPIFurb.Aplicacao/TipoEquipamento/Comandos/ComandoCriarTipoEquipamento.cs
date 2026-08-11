using RestAPIFurb.Aplicacao.Comum.Comandos;
using RestAPIFurb.Aplicacao.TipoEquipamento.Dto;
using RestAPIFurb.Aplicacao.TipoEquipamento.Requisicoes;

namespace RestAPIFurb.Aplicacao.TipoEquipamento.Comandos;

public sealed class ComandoCriarTipoEquipamento
    : ComandoCriarBase<NovoTipoEquipamentoRequisicao, TipoEquipamentoDto>
{
}
