using ApiCuentas.Domain;

namespace ApiCuentas.Application;

public interface ICuentaService
{
    IReadOnlyList<Cuenta> ObtenerTodas();

    Cuenta? ObtenerPorId(int id);

    Cuenta Crear(string nombre, decimal saldo, bool activa);

    Cuenta? Actualizar(
        int id,
        string nombre,
        decimal saldo,
        bool activa
    );

    bool Eliminar(int id);
}