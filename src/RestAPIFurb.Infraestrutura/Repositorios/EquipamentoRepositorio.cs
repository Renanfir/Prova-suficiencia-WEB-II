using Microsoft.EntityFrameworkCore;
using RestAPIFurb.Dominio.Entidades;
using RestAPIFurb.Dominio.Repositorios;
using RestAPIFurb.Infraestrutura.Contexto;

namespace RestAPIFurb.Infraestrutura.Repositorios;

public sealed class EquipamentoRepositorio : IEquipamentoRepositorio
{
    private readonly ContextoRestApiFurb _contexto;

    public EquipamentoRepositorio(ContextoRestApiFurb contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Equipamento>> ListarAsync(
        string? nome,
        int? tipoId,
        CancellationToken cancelamento = default)
    {
        // AsNoTracking: consulta de leitura pura, nao precisa do change tracker.
        // Include: o contrato JSON exige o objeto "tipo" aninhado.
        var consulta = _contexto.Equipamentos
                                .AsNoTracking()
                                .Include(equipamento => equipamento.Tipo)
                                .AsQueryable();

        if (!string.IsNullOrWhiteSpace(nome))
        {
            // ToLower() e traduzido para lower() no SQL pelo provider, entao a busca
            // sem diferenciar caixa acontece no banco, e nao em memoria.
            var alvo = nome.Trim().ToLowerInvariant();
            consulta = consulta.Where(equipamento => equipamento.Nome.ToLower().Contains(alvo));
        }

        if (tipoId is > 0)
        {
            var tipoAlvo = tipoId.Value;
            consulta = consulta.Where(equipamento => equipamento.TipoEquipamentoId == tipoAlvo);
        }

        return await consulta
                     .OrderBy(equipamento => equipamento.Id)
                     .ToListAsync(cancelamento);
    }

    public async Task<Equipamento?> ObterPorIdAsync(int id, CancellationToken cancelamento = default) =>
        // Sem AsNoTracking de proposito: a mesma instancia e reaproveitada pelo PUT
        // e pelo DELETE, e o change tracker e quem detecta o que mudou.
        await _contexto.Equipamentos
                       .Include(equipamento => equipamento.Tipo)
                       .FirstOrDefaultAsync(equipamento => equipamento.Id == id, cancelamento);

    public async Task<bool> ExisteComNomeETipoAsync(
        string nome,
        int tipoEquipamentoId,
        int? idIgnorado = null,
        CancellationToken cancelamento = default)
    {
        var alvo = (nome ?? string.Empty).Trim().ToLowerInvariant();

        var consulta = _contexto.Equipamentos
                                .AsNoTracking()
                                .Where(equipamento => equipamento.TipoEquipamentoId == tipoEquipamentoId
                                                      && equipamento.Nome.ToLower() == alvo);

        if (idIgnorado is > 0)
        {
            var idDesconsiderado = idIgnorado.Value;
            consulta = consulta.Where(equipamento => equipamento.Id != idDesconsiderado);
        }

        return await consulta.AnyAsync(cancelamento);
    }

    public void Adicionar(Equipamento equipamento) => _contexto.Equipamentos.Add(equipamento);

    public void Atualizar(Equipamento equipamento)
    {
        // Detalhe que vale explicar na arguicao: a instancia que chega aqui veio do
        // ObterPorIdAsync e ja esta RASTREADA, entao o change tracker sozinho ja sabe
        // o que mudou. Chamar Update() incondicionalmente marcaria todo o grafo como
        // Modified - incluindo o TipoEquipamento carregado pelo Include - e o PUT
        // emitiria um UPDATE inutil em tipos_equipamento.
        // Update() so e necessario quando a entidade nao esta sendo rastreada
        // (cenario de contexto desconectado).
        if (_contexto.Entry(equipamento).State == EntityState.Detached)
        {
            _contexto.Equipamentos.Update(equipamento);
        }
    }

    public void Remover(Equipamento equipamento) => _contexto.Equipamentos.Remove(equipamento);
}
