namespace ApiCuentas.Domain;

public sealed record Cuenta(
    int Id,
    string Nombre,
    decimal Saldo,
    bool Activa
);