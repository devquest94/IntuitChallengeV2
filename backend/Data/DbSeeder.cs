using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db, CalendarioConsultas calendario)
    {
        using var transaccion = db.Database.BeginTransaction();
        if (db.Sedes.Any()) return;

        var hoy = calendario.AhoraLocal;
        var y = hoy.Year;

        var sedes = new[]
        {
            new Sede { Nombre = "Palermo",   Direccion = "Av. Santa Fe 3500, CABA" },
            new Sede { Nombre = "Belgrano",  Direccion = "Av. Cabildo 1200, CABA"  },
            new Sede { Nombre = "San Telmo", Direccion = "Defensa 850, CABA"       }
        };
        db.Sedes.AddRange(sedes);
        db.SaveChanges();

        var profesionales = new[]
        {
            new Profesional { NombreCompleto = "Dr. Alejandro Ríos",   Especialidad = "Clínica Médica", SedeId = sedes[0].Id },
            new Profesional { NombreCompleto = "Dra. Valentina Mora",  Especialidad = "Pediatría",      SedeId = sedes[0].Id },
            new Profesional { NombreCompleto = "Dr. Carlos Benítez",   Especialidad = "Cardiología",    SedeId = sedes[1].Id },
            new Profesional { NombreCompleto = "Lic. Julieta Arana",   Especialidad = "Nutrición",      SedeId = sedes[1].Id },
            new Profesional { NombreCompleto = "Lic. Tomás Ibarra",    Especialidad = "Nutrición",      SedeId = sedes[2].Id },
            new Profesional { NombreCompleto = "Dr. Martín Gutiérrez", Especialidad = "Traumatología",  SedeId = sedes[2].Id }
        };
        db.Profesionales.AddRange(profesionales);
        db.SaveChanges();

        var clinica = profesionales[0];
        var cardio  = profesionales[2];
        var nutri1  = profesionales[3];
        var nutri2  = profesionales[4];

        Afiliado CrearAfiliado(string nombre, string dni, string email, string tel, int usadas, bool bloqueado, DateTime? fechaBloqueo, DateTime alta) =>
            new Afiliado
            {
                NombreCompleto = nombre, DNI = dni, Email = email, Telefono = tel, Plan = "Plan Integral",
                ConsultasUsadas = usadas, Bloqueado = bloqueado, FechaBloqueo = fechaBloqueo,
                CreatedAt = CalendarioConsultas.HoraLocalAUtc(alta), IsActive = true
            };

        var afiliados = new[]
        {
            CrearAfiliado("Afiliado Demo 01", "98000001", "demo01@example.test", "1100000001", 0, false, null, new DateTime(y - 1, 11, 4)),
            CrearAfiliado("Afiliado Demo 02", "98000002", "demo02@example.test", "1100000002", 5, false, null, new DateTime(y - 1, 12, 14)),
            CrearAfiliado("Afiliado Demo 03", "98000003", "demo03@example.test", "1100000003", 6, false, null, new DateTime(y - 1, 12, 23)),
            CrearAfiliado("Afiliado Demo 04", "98000004", "demo04@example.test", "1100000004", 1, false, null, new DateTime(y - 1, 12, 30)),
            CrearAfiliado("Afiliado Demo 05", "98000005", "demo05@example.test", "1100000005", 1, false, null, new DateTime(y - 1, 10, 25)),
            CrearAfiliado("Afiliado Demo 06", "98000006", "demo06@example.test", "1100000006", 0, false, null, new DateTime(y, 1, 4)),
            CrearAfiliado("Afiliado Demo 07", "98000007", "demo07@example.test", "1100000007", 0, true,  new DateTime(y, 4, 19), new DateTime(y - 1, 10, 27)),
            CrearAfiliado("Afiliado Demo 08", "98000008", "demo08@example.test", "1100000008", 1, false, null, new DateTime(y - 2, 3, 14))
        };
        db.Afiliados.AddRange(afiliados);
        db.SaveChanges();

        var consultas = new List<Consulta>();

        void AgregarConsulta(Afiliado a, Profesional p, DateTime fecha, EstadoConsulta estado, ModalidadConsulta modalidad, string motivo)
        {
            // Los ejemplos se generan en cualquier mes del año sin inventar atenciones futuras.
            if (estado is not EstadoConsulta.Pendiente && fecha > hoy)
                return;

            consultas.Add(new Consulta
            {
                AfiliadoId = a.Id,
                ProfesionalId = p.Id,
                FechaHora = fecha,
                Estado = estado,
                Modalidad = modalidad,
                FechaCreacion = fecha < hoy ? CalendarioConsultas.HoraLocalAUtc(fecha.AddDays(-5)) : calendario.AhoraUtc,
                Motivo = motivo
            });
        }

        // 1: sin historial de nutrición
        AgregarConsulta(afiliados[0], clinica, hoy.Date.AddDays(10).AddHours(9), EstadoConsulta.Pendiente, ModalidadConsulta.Presencial, "Control anual");

        // 2: 5 consultas de nutrición en el año (junio a octubre)
        for (var m = 6; m <= 10; m++)
            AgregarConsulta(afiliados[1], nutri1, new DateTime(y, m, 10, 11, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Presencial, "Seguimiento nutricional");

        // 3: 6 consultas de nutrición en el año (enero a junio)
        for (var m = 1; m <= 6; m++)
            AgregarConsulta(afiliados[2], nutri2, new DateTime(y, m, 10, 10, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Presencial, "Seguimiento nutricional");

        // 4: ya tuvo una consulta de nutrición en el mes corriente
        AgregarConsulta(afiliados[3], nutri1, new DateTime(y, hoy.Month, 1, 10, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Presencial, "Plan alimentario");

        // 5: una virtual atendida y una presencial cancelada
        var mesAnterior = hoy.AddMonths(-1);
        var dosMesesAtras = hoy.AddMonths(-2);
        AgregarConsulta(afiliados[4], nutri1, new DateTime(mesAnterior.Year, mesAnterior.Month, 15, 16, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Virtual, "Consulta de seguimiento");
        AgregarConsulta(afiliados[4], nutri2, new DateTime(dosMesesAtras.Year, dosMesesAtras.Month, 15, 16, 0, 0), EstadoConsulta.Cancelado, ModalidadConsulta.Presencial, "Primera consulta");

        // 6: una inasistencia y una consulta futura
        AgregarConsulta(afiliados[5], nutri2, new DateTime(mesAnterior.Year, mesAnterior.Month, 20, 9, 0, 0), EstadoConsulta.Inasistencia, ModalidadConsulta.Presencial, "Control de peso");
        AgregarConsulta(afiliados[5], nutri1, hoy.Date.AddDays(20).AddHours(15), EstadoConsulta.Pendiente, ModalidadConsulta.Presencial, "Control de peso");

        // 7: afiliado bloqueado
        AgregarConsulta(afiliados[6], clinica, new DateTime(y, 2, 12, 9, 0, 0), EstadoConsulta.Cancelado, ModalidadConsulta.Presencial, "Chequeo general");

        // 8: consulta de nutrición del año anterior y una de cardiología de este año
        AgregarConsulta(afiliados[7], nutri1, new DateTime(y - 1, 12, 15, 11, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Presencial, "Plan alimentario");
        AgregarConsulta(afiliados[7], cardio, new DateTime(y, 3, 8, 11, 0, 0), EstadoConsulta.Atendido, ModalidadConsulta.Presencial, "Electrocardiograma de rutina");

        db.Consultas.AddRange(consultas);
        db.SaveChanges();
        transaccion.Commit();
    }
}
