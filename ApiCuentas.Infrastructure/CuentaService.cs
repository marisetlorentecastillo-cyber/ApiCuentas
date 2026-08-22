using ApiCuentas.Application;
using ApiCuentas.Domain;
using Microsoft.EntityFrameworkCore;

namespace ApiCuentas.Infrastructure;

public sealed class CuentaService : ICuentaService
{
    private readonly AppDbContext contexto;

    public CuentaService(AppDbContext contexto)
    {
        this.contexto = contexto;
    }

    public IReadOnlyList<Cuenta> ObtenerTodas()
    {
        return contexto.Cuentas
            .AsNoTracking()
            .ToList();
    }

    public Cuenta? ObtenerPorId(int id)
    {
        return contexto.Cuentas
            .AsNoTracking()
            .FirstOrDefault(cuenta => cuenta.Id == id);
    }

    public Cuenta Crear(string nombre, decimal saldo, bool activa)
    {
        var nuevaCuenta = new Cuenta(
            0,
            nombre,
            saldo,
            activa
        );

        contexto.Cuentas.Add(nuevaCuenta);
        contexto.SaveChanges();

        return nuevaCuenta;
    }

    public Cuenta? Actualizar(
        int id,
        string nombre,
        decimal saldo,
        bool activa
    )
    {
        var cuenta = contexto.Cuentas.Find(id);

        if (cuenta is null)
        {
            return null;
        }

        contexto.Entry(cuenta).CurrentValues.SetValues(
            new Cuenta(
                id,
                nombre,
                saldo,
                activa
            )
        );

        contexto.SaveChanges();

        return cuenta;
    }

    public bool Eliminar(int id)
    {
        var cuenta = contexto.Cuentas.Find(id);

        if (cuenta is null)
        {
            return false;
        }

        contexto.Cuentas.Remove(cuenta);
        contexto.SaveChanges();

        return true;
    }
}