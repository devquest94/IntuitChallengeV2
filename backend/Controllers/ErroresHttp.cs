using ConsultasPlan.Services;
using Microsoft.AspNetCore.Mvc;

namespace ConsultasPlan.Controllers;

internal static class ErroresHttp
{
    internal static ObjectResult ResponderFalla(this ControllerBase controlador, Falla falla)
    {
        var estado = falla.Tipo switch
        {
            TipoFalla.DatosInvalidos => StatusCodes.Status400BadRequest,
            TipoFalla.NoEncontrado => StatusCodes.Status404NotFound,
            TipoFalla.Conflicto => StatusCodes.Status409Conflict,
            _ => throw new ArgumentOutOfRangeException(nameof(falla))
        };

        var respuesta = controlador.Problem(title: "No se pudo completar la operación.", detail: falla.Mensaje, statusCode: estado);
        var problema = (ProblemDetails)respuesta.Value!;
        problema.Extensions["code"] = falla.Codigo;
        if (falla.Periodo is not null)
            problema.Extensions["periodo"] = falla.Periodo;

        return respuesta;
    }
}
