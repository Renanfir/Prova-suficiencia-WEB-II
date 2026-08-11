using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Infraestrutura.Repositorios;

public sealed class TipoEquipamentoRepositorio : ITipoEquipamentoRepositorio
{
    private readonly ContextoRestApiFurb _contexto;

    public TipoEquipamentoRepositorio(ContextoRestApiFurb contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<TipoEquipamento>> ListarAsync(CancellationToken cancelamento = default) =>
        await _contexto.TiposEquipamento
                       .AsNoTracking()
                       .OrderBy(tipo => tipo.Id)
                       .ToListAsync(cancelamento);

    public async Task<TipoEquipamento?> ObterPorIdAsync(int id, CancellationToken cancelamento = default) =>
        await _contexto.TiposEquipamento
                       .FirstOrDefaultAsync(tipo => tipo.Id == id, cancelamento);

    public async Task<TipoEquipamento?> ObterPorNomeAsync(string nome, CancellationToken cancelamento = default)
    {
        var alvo = (nome ?? string.Empty).Trim().ToLowerInvariant();

        // Comparacao case-insensitive: "IMPRESSORA", "Impressora" e "impressora"
        // devem apontar para o mesmo tipo, evitando duplicatas so por causa da caixa.
        return await _contexto.TiposEquipamento
                              .FirstOrDefaultAsync(tipo => tipo.Nome.ToLower() == alvo, cancelamento);
    }

    public async Task<bool> PossuiEquipamentosVinculadosAsync(
        int tipoEquipamentoId,
        CancellationToken cancelamento = default) =>
        await _contexto.Equipamentos
                       .AsNoTracking()
                       .AnyAsync(equipamento => equipamento.TipoEquipamentoId == tipoEquipamentoId, cancelamento);

    public void Adicionar(TipoEquipamento tipo) => _contexto.TiposEquipamento.Add(tipo);

    public void Remover(TipoEquipamento tipo) => _contexto.TiposEquipamento.Remove(tipo);
}
