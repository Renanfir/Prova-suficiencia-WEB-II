using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestAPIFurb.Api.Comum;
using RestAPIFurb.Aplicacao.Comum.Dto;

namespace RestAPIFurb.Api.Controllers;

[Route("saude")]
public sealed class SaudeController : AcoesBase
{
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(SaudeDto), StatusCodes.Status200OK)]
    public ActionResult<SaudeDto> Verificar() => Ok(new SaudeDto());
}
