using ApiCuentas.Application.DTOs;
using FluentValidation;

namespace ApiCuentas.Application.Validators;

public class CrearCuentaDtoValidator : AbstractValidator<CrearCuentaDto>
{
    public CrearCuentaDtoValidator()
    {
        RuleFor(x => x.Nombre)
            .NotEmpty()
            .WithMessage("El nombre de la cuenta es obligatorio.");

        RuleFor(x => x.Saldo)
            .GreaterThanOrEqualTo(0)
            .WithMessage("El saldo no puede ser negativo.");
    }
}