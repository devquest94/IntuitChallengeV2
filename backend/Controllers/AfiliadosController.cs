using ConsultasPlan.Contratos;
using ConsultasPlan.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class AfiliadosController(AfiliadosService afiliados) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AfiliadoDto>>> GetAll(CancellationToken ct) =>
        Ok(await afiliados.ListarAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AfiliadoDto>> GetById(int id, CancellationToken ct)
    {
        var afiliado = await afiliados.ObtenerAsync(id, ct);
        return afiliado is null ? NotFound() : Ok(afiliado);
    }

    [HttpPost]
    public async Task<ActionResult<AfiliadoDto>> Create(GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var afiliado = await afiliados.CrearAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = afiliado.Id }, afiliado);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AfiliadoDto>> Update(int id, GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var afiliado = await afiliados.ActualizarAsync(id, request, ct);
        return afiliado is null ? NotFound() : Ok(afiliado);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await afiliados.DarDeBajaAsync(id, ct) ? NoContent() : NotFound();
}
