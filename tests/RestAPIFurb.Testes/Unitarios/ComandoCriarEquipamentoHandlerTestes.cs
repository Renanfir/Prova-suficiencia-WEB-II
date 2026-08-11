using RestAPIFurb.Aplicacao.Comum.Erros;
using RestAPIFurb.Aplicacao.Equipamento.Comandos;
using RestAPIFurb.Aplicacao.Equipamento.Requisicoes;
using RestAPIFurb.Testes.Comum;

namespace RestAPIFurb.Testes.Unitarios;

/// <summary>
/// Testes do <see cref="ComandoCriarEquipamentoHandler"/> sem passar por HTTP: o
/// handler e exercitado direto, com os repositorios reais sobre SQLite em memoria.
/// E o que prova que a decisao de negocio mora no handler, e nao no controller.
/// </summary>
public sealed class ComandoCriarEquipamentoHandlerTestes
{
    [Fact]
    public async Task Handle_ComTipoExistente_DeveCriarODtoDoEquipamento()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var computador = banco.InserirTipo("Computador");

        var handler = new ComandoCriarEquipamentoHandler(
            banco.Equipamentos,
            banco.Tipos,
            banco.UnidadeDeTrabalho);

        var comando = new ComandoCriarEquipamento
        {
            Dados = new CriarEquipamentoRequisicao
            {
                Nome = "Imp HP",
                Tipo = new CriarTipoEquipamentoRequisicao { Id = computador.Id },
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsSuccess.Should().BeTrue();
        resultado.Value.Id.Should().BeGreaterThan(0);
        resultado.Value.Nome.Should().Be("Imp HP");
        resultado.Value.Tipo.Id.Should().Be(computador.Id);
        resultado.Value.Tipo.Nome.Should().Be("Computador");

        // O handler nao pode apenas devolver o DTO: a unidade de trabalho tem que ter
        // confirmado a transacao.
        var gravado = banco.LerEquipamentoGravado(resultado.Value.Id);

        gravado.Should().NotBeNull();
        gravado!.Nome.Should().Be("Imp HP");
        gravado.TipoEquipamentoId.Should().Be(computador.Id);
    }

    [Fact]
    public async Task Handle_ComNomeJaUsadoNoMesmoTipo_DeveFalharComConflito()
    {
        using var banco = new AjudanteBancoEmMemoria();
        var computador = banco.InserirTipo("Computador");
        banco.InserirEquipamento("Notebook Dell", computador);

        var handler = new ComandoCriarEquipamentoHandler(
            banco.Equipamentos,
            banco.Tipos,
            banco.UnidadeDeTrabalho);

        var comando = new ComandoCriarEquipamento
        {
            Dados = new CriarEquipamentoRequisicao
            {
                Nome = "Notebook Dell",
                Tipo = new CriarTipoEquipamentoRequisicao { Id = computador.Id },
            },
        };

        var resultado = await handler.Handle(comando, CancellationToken.None);

        resultado.IsFailed.Should().BeTrue();

        // O tipo do erro e o que o AcoesBase usa para escolher o 409: se ele mudar, o
        // status HTTP muda com ele.
        resultado.Errors.Should().ContainSingle().Which.Should().BeOfType<Conflito>();
        resultado.Errors[0].Message.Should().Be(
            FabricaErros.EquipamentoDuplicado("Notebook Dell", "Computador").Message);
    }
}
