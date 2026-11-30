using ConsultasPlan.Contratos;
using ConsultasPlan.Models;
using ConsultasPlan.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class ConsultasController(ConsultasService consultas) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ConsultaDto>>> GetAll(CancellationToken ct) =>
        Ok(await consultas.ListarAsync(ct));

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ConsultaDto), 200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ConsultaDto>> GetById(int id, CancellationToken ct)
    {
        var consulta = await consultas.ObtenerAsync(id, ct);
        return consulta is null ? NotFound() : Ok(consulta);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ConsultaDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<ActionResult<ConsultaDto>> CrearConsulta(CrearConsultaRequest request, CancellationToken ct)
    {
        var resultado = await consultas.CrearAsync(request, ct);
        return resultado.Falla is { } falla
            ? this.ResponderFalla(falla)
            : CreatedAtAction(nameof(GetById), new { id = resultado.Datos!.Id }, resultado.Datos);
    }

    [HttpPost("{id:int}/cancelacion")]
    [ProducesResponseType(typeof(ConsultaDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<ConsultaDto>> CancelarConsulta(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Cancelado, ct);

    [HttpPost("{id:int}/inasistencia")]
    [ProducesResponseType(typeof(ConsultaDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<ConsultaDto>> MarcarInasistencia(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Inasistencia, ct);

    [HttpPost("{id:int}/atencion")]
    [ProducesResponseType(typeof(ConsultaDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<ConsultaDto>> RegistrarAtencion(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Atendido, ct);

    [HttpPut("{id:int}/estado")]
    [ProducesResponseType(typeof(ConsultaDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public Task<ActionResult<ConsultaDto>> ActualizarEstado(int id, ActualizarEstadoRequest request, CancellationToken ct) =>
        AplicarEstadoAsync(id, request.Estado!.Value, ct);

    private async Task<ActionResult<ConsultaDto>> AplicarEstadoAsync(int id, EstadoConsulta destino, CancellationToken ct)
    {
        var resultado = await consultas.CambiarEstadoAsync(id, destino, ct);
        return resultado.Falla is { } falla ? this.ResponderFalla(falla) : Ok(resultado.Datos);
    }
}
