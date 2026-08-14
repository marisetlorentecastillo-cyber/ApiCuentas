# API Cuentas

API REST desarrollada con ASP.NET Core para administrar cuentas. El proyecto demuestra arquitectura por capas, contenedores Docker, despliegue en Kubernetes con Helm, logging estructurado con Serilog y centralización de logs en Seq.

## Arquitectura

La solución está separada en los siguientes proyectos:

- `ApiCuentas.Domain`: entidades del dominio.
- `ApiCuentas.Application`: contratos y casos de uso.
- `ApiCuentas.Infrastructure`: implementación de servicios.
- `ApiCuentas`: configuración y endpoints de la API.

## Requisitos

- .NET SDK 10
- Docker
- Minikube
- kubectl
- Helm

## Endpoints

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/v1/cuentas` | Obtiene todas las cuentas |
| GET | `/api/v1/cuentas/{id}` | Obtiene una cuenta por identificador |
| POST | `/api/v1/cuentas` | Crea una cuenta |
| PUT | `/api/v1/cuentas/{id}` | Actualiza una cuenta |
| DELETE | `/api/v1/cuentas/{id}` | Elimina una cuenta |
| GET | `/api/v1/prueba-error` | Genera un error controlado para comprobar observabilidad |

## Ejecución local con .NET

```bash
dotnet restore
dotnet run