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
    public async Task<ActionResult<ConsultaDto>> GetById(int id, CancellationToken ct)
    {
        var consulta = await consultas.ObtenerAsync(id, ct);
        return consulta is null ? NotFound() : Ok(consulta);
    }

    [HttpPost]
    public async Task<ActionResult<ConsultaDto>> CrearConsulta(CrearConsultaRequest request, CancellationToken ct)
    {
        var resultado = await consultas.CrearAsync(request, ct);
        return resultado.Falla is { } falla
            ? ResponderFalla(falla)
            : CreatedAtAction(nameof(GetById), new { id = resultado.Datos!.Id }, resultado.Datos);
    }

    [HttpPost("{id:int}/cancelacion")]
    public Task<ActionResult<ConsultaDto>> CancelarConsulta(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Cancelado, ct);

    [HttpPost("{id:int}/inasistencia")]
    public Task<ActionResult<ConsultaDto>> MarcarInasistencia(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Inasistencia, ct);

    [HttpPost("{id:int}/atencion")]
    public Task<ActionResult<ConsultaDto>> RegistrarAtencion(int id, CancellationToken ct) =>
        AplicarEstadoAsync(id, EstadoConsulta.Atendido, ct);

    [HttpPut("{id:int}/estado")]
    public Task<ActionResult<ConsultaDto>> ActualizarEstado(int id, ActualizarEstadoRequest request, CancellationToken ct) =>
        AplicarEstadoAsync(id, request.Estado!.Value, ct);

    private async Task<ActionResult<ConsultaDto>> AplicarEstadoAsync(int id, EstadoConsulta destino, CancellationToken ct)
    {
        var resultado = await consultas.CambiarEstadoAsync(id, destino, ct);
        return resultado.Falla is { } falla ? ResponderFalla(falla) : Ok(resultado.Datos);
    }

    private ObjectResult ResponderFalla(FallaConsulta falla)
    {
        var estado = falla.Tipo switch
        {
            TipoFallaConsulta.DatosInvalidos => StatusCodes.Status400BadRequest,
            TipoFallaConsulta.NoEncontrado => StatusCodes.Status404NotFound,
            TipoFallaConsulta.Conflicto => StatusCodes.Status409Conflict,
            _ => throw new ArgumentOutOfRangeException(nameof(falla))
        };

        var respuesta = Problem(title: "No se pudo completar la operación.", detail: falla.Mensaje, statusCode: estado);
        var problema = (ProblemDetails)respuesta.Value!;
        problema.Extensions["code"] = falla.Codigo;
        if (falla.Periodo is not null)
            problema.Extensions["periodo"] = falla.Periodo;

        return respuesta;
    }
}
