using ApiCuentas.Application;
using ApiCuentas.Domain;

namespace ApiCuentas.Infrastructure;

public sealed class CuentaService : ICuentaService
{
    private readonly List<Cuenta> cuentas =
    [
        new Cuenta(1, "Cuenta principal", 500000, true),
        new Cuenta(2, "Cuenta secundaria", 250000, false)
    ];

    public IReadOnlyList<Cuenta> ObtenerTodas()
    {
        return cuentas;
    }

    public Cuenta? ObtenerPorId(int id)
    {
        return cuentas.FirstOrDefault(cuenta => cuenta.Id == id);
    }

    public Cuenta Crear(string nombre, decimal saldo, bool activa)
    {
        var nuevoId = cuentas.Count == 0
            ? 1
            : cuentas.Max(cuenta => cuenta.Id) + 1;

        var nuevaCuenta = new Cuenta(
            nuevoId,
            nombre,
            saldo,
            activa
        );

        cuentas.Add(nuevaCuenta);

        return nuevaCuenta;
    }

    public Cuenta? Actualizar(
        int id,
        string nombre,
        decimal saldo,
        bool activa
    )
    {
        var posicion = cuentas.FindIndex(cuenta => cuenta.Id == id);

        if (posicion == -1)
        {
            return null;
        }

        var cuentaActualizada = new Cuenta(
            id,
            nombre,
            saldo,
            activa
        );

        cuentas[posicion] = cuentaActualizada;

        return cuentaActualizada;
    }

    public bool Eliminar(int id)
    {
        var cuenta = cuentas.FirstOrDefault(cuenta => cuenta.Id == id);

        if (cuenta is null)
        {
            return false;
        }

        cuentas.Remove(cuenta);

        return true;
    }
}