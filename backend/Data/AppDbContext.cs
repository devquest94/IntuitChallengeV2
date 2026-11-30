using Microsoft.EntityFrameworkCore;
using ConsultasPlan.Models;

namespace ConsultasPlan.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Afiliado> Afiliados => Set<Afiliado>();
    public DbSet<Consulta> Consultas => Set<Consulta>();
    public DbSet<Profesional> Profesionales => Set<Profesional>();
    public DbSet<Sede> Sedes => Set<Sede>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var afiliados = modelBuilder.Entity<Afiliado>();
        // Estos nombres físicos se mantienen para abrir también las bases anteriores.
        afiliados.Property(a => a.CreatedAt).HasColumnName("createdAt");
        afiliados.Property(a => a.IsActive).HasColumnName("isActive");

        modelBuilder.Entity<Consulta>()
            .Property(c => c.Estado)
            .HasConversion<string>();

        modelBuilder.Entity<Consulta>()
            .Property(c => c.Modalidad)
            .HasConversion<string>();

        modelBuilder.Entity<Consulta>()
            .HasOne(c => c.Afiliado)
            .WithMany()
            .HasForeignKey(c => c.AfiliadoId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
