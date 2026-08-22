namespace ApiCuentas.Application.DTOs;

public class CrearCuentaDto
{
    public string Nombre { get; set; } = string.Empty;

    public decimal Saldo { get; set; }

    public bool Activa { get; set; }
}