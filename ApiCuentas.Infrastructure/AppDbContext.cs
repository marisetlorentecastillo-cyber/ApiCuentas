using ApiCuentas.Domain;
using Microsoft.EntityFrameworkCore;

namespace ApiCuentas.Infrastructure;

// Representa la conexión entre la aplicación y la base de datos.
// Cada DbSet representa una tabla administrada por Entity Framework Core.
public sealed class AppDbContext : DbContext
{
    // Recibe desde Program.cs la configuración de PostgreSQL.
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    // Representa la tabla "Cuentas" de la base de datos.
    public DbSet<Cuenta> Cuentas => Set<Cuenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configura la entidad Cuenta y la tabla donde se almacenará.
        modelBuilder.Entity<Cuenta>(entidad =>
        {
            entidad.ToTable("Cuentas");

            // Define el Id como clave primaria.
            entidad.HasKey(cuenta => cuenta.Id);

            // PostgreSQL generará automáticamente el Id.
            entidad.Property(cuenta => cuenta.Id)
                .ValueGeneratedOnAdd();

            entidad.Property(cuenta => cuenta.Nombre)
                .IsRequired()
                .HasMaxLength(100);

            entidad.Property(cuenta => cuenta.Saldo)
                .HasPrecision(18, 2);

            entidad.Property(cuenta => cuenta.Activa)
                .IsRequired();
        });
    }
}