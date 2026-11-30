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
    [ProducesResponseType(typeof(AfiliadoDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AfiliadoDto>> GetById(int id, CancellationToken ct)
    {
        var afiliado = await afiliados.ObtenerAsync(id, ct);
        return afiliado is null ? NotFound() : Ok(afiliado);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AfiliadoDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<ActionResult<AfiliadoDto>> Create(GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var resultado = await afiliados.CrearAsync(request, ct);
        return resultado.Falla is { } falla ? this.ResponderFalla(falla)
            : CreatedAtAction(nameof(GetById), new { id = resultado.Datos!.Id }, resultado.Datos);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AfiliadoDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<AfiliadoDto>> Update(int id, GuardarAfiliadoRequest request, CancellationToken ct)
    {
        var resultado = await afiliados.ActualizarAsync(id, request, ct);
        return resultado.Falla is { } falla ? this.ResponderFalla(falla) : Ok(resultado.Datos);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await afiliados.DarDeBajaAsync(id, ct) ? NoContent() : NotFound();
}
