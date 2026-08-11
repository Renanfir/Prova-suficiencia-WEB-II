using Microsoft.AspNetCore.Mvc;

namespace RestAPIFurb.Api.Filtros;

public sealed class FiltroEquipamento
{
    [FromQuery(Name = "nome")]
    public string? Nome { get; set; }

    [FromQuery(Name = "tipoId")]
    public int? TipoId { get; set; }
}
