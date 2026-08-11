using RestAPIFurb.Aplicacao.Comum;
using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Equipamento.Comandos;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Aplicacao.Equipamento.Validacoes;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes do <see cref="ComandoAtualizarEquipamentoHandler"/>. Aqui a distincao
/// "campo ausente" x "campo enviado como null" e construida em memoria, com
/// <see cref="Opcional{T}"/>, sem depender da desserializacao do JSON.
/// </summary>
public sealed class ComandoAtualizarEquipamentoHandlerTestes
{
    [Fact]
    public async Task Handle_ComNomeEnviadoComoNulo_DeveFalharSemAlterarOEquipamento()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var computador = banco.InserirTipo("Computador");
        var equipamento = banco.InserirEquipamento("Notebook Dell", computador);

        var handler = new ComandoAtualizarEquipamentoHandler(
            banco.Equipamentos,
            banco.Tipos,
            banco.UnidadeDeTrabalho);

        var comando = new ComandoAtualizarEquipamento
        {
            Id = equipamento.Id,
            Dados = new AtualizarEquipamentoRequisicao
            {
                // Definido com valor nulo: e a tentativa de remover o atributo, que o
                // enunciado proibe. Um campo simplesmente ausente seria ignorado.
                Nome = Opcional<string?>.De(null),
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsFailed.Should().BeTrue();
        resultado.Errors.Should().ContainSingle().Which.Should().BeOfType<RequisicaoInvalida>();
        resultado.Errors[0].Message.Should().Be(ValidacoesEquipamento.MensagemRemocaoProibida);

        // A falha e devolvida antes de qualquer SaveChanges: o registro fica intacto.
        banco.LerEquipamentoGravado(equipamento.Id)!.Nome.Should().Be("Notebook Dell");
    }

    [Fact]
    public async Task Handle_SemNenhumCampoInformado_DeveFalharComRequisicaoInvalida()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var computador = banco.InserirTipo("Computador");
        var equipamento = banco.InserirEquipamento("Notebook Dell", computador);

        var handler = new ComandoAtualizarEquipamentoHandler(
            banco.Equipamentos,
            banco.Tipos,
            banco.UnidadeDeTrabalho);

        var comando = new ComandoAtualizarEquipamento
        {
            Id = equipamento.Id,
            Dados = new AtualizarEquipamentoRequisicao(),
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsFailed.Should().BeTrue();
        resultado.Errors.Should().ContainSingle().Which.Should().BeOfType<RequisicaoInvalida>();
        resultado.Errors[0].Message.Should().Be(ValidacoesEquipamento.MensagemPutVazio);
    }

    [Fact]
    public async Task Handle_QuandoOEquipamentoNaoExiste_DeveFalharComEntidadeNaoExiste()
    {
        using var banco = new AjudanteBancoEmMemoria();

        var handler = new ComandoAtualizarEquipamentoHandler(
            banco.Equipamentos,
            banco.Tipos,
            banco.UnidadeDeTrabalho);

        var comando = new ComandoAtualizarEquipamento
        {
            Id = 999,
            Dados = new AtualizarEquipamentoRequisicao
            {
                Nome = Opcional<string?>.De("Notebook Dell G15"),
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsFailed.Should().BeTrue();
        resultado.Errors.Should().ContainSingle().Which.Should().BeOfType<EntidadeNaoExiste>();
        resultado.Errors[0].Message.Should().Be(FabricaErros.EquipamentoNaoEncontrado(999).Message);
    }
}
