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
## Persistencia con PostgreSQL

La API utiliza PostgreSQL como base de datos y Entity Framework Core con el proveedor Npgsql.

La cadena de conexión se obtiene mediante configuración:

```text
ConnectionStrings__PostgreSQL
```

Las credenciales sensibles se suministran mediante variables de entorno y Secrets de Kubernetes/Helm, evitando almacenarlas directamente en el código fuente.

Se incluyen migraciones de Entity Framework Core para crear y mantener el esquema de la base de datos.

## Validaciones

La creación de cuentas utiliza FluentValidation para validar los datos de entrada antes de procesarlos.

Ejemplo de solicitud:

```json
{
  "nombre": "Cuenta principal",
  "saldo": 500000,
  "activa": true
}
```

## Docker

La aplicación puede construirse como imagen Docker:

```bash
docker build -t apicuentas:v2 .
```

También se dispone de `compose.yaml` para ejecutar los componentes necesarios en contenedores.

## Kubernetes

Los manifiestos se encuentran en:

```text
k8s/
```

El despliegue incluye:

- Deployment de la API con múltiples réplicas.
- Service para exponer la API.
- ConfigMap para configuración no sensible.
- Secret para configuración sensible.
- PostgreSQL desplegado mediante StatefulSet.
- Service headless para PostgreSQL.
- Persistencia mediante `volumeClaimTemplates`.
- Readiness Probe.
- Liveness Probe.
- Seq para centralización de logs.

La persistencia fue comprobada creando una cuenta, eliminando el Pod `postgres-0` y verificando posteriormente que Kubernetes recreó el Pod y que la cuenta continuaba disponible.

## Helm

El chart se encuentra en:

```text
helm/apicuentas/
```

Se incluyen valores específicos para los ambientes:

```text
values-dev.yaml
values-qa.yaml
```

Validación del chart para DEV:

```bash
helm lint helm/apicuentas \
  -f helm/apicuentas/values-dev.yaml \
  --set secret.postgresPassword=clave-prueba
```

Validación para QA:

```bash
helm lint helm/apicuentas \
  -f helm/apicuentas/values-qa.yaml \
  --set secret.postgresPassword=clave-prueba
```

Ambas configuraciones fueron validadas correctamente mediante `helm lint`.

## Observabilidad

La aplicación utiliza Serilog para generar logging estructurado.

Los logs se escriben en consola y pueden enviarse a Seq mediante:

```text
Seq__ServerUrl
```

Además, `UseSerilogRequestLogging()` registra información de las solicitudes HTTP, incluyendo método, ruta, código de respuesta y tiempo de ejecución.

## Pruebas automatizadas

La solución incluye el proyecto:

```text
ApiCuentas.Tests
```

Las pruebas se ejecutan con:

```bash
dotnet test ApiCuentas.slnx
```

Resultado validado:

```text
Total: 1
Correcto: 1
Con errores: 0
```

## CI/CD con GitHub Actions

El workflow de integración continua se encuentra en:

```text
.github/workflows/ci.yml
```

Se ejecuta ante:

- `push` sobre `main`.
- `pull_request` hacia `main`.
- Ejecución manual mediante `workflow_dispatch`.

El job de validación ejecuta:

```text
Checkout
   ↓
Restore
   ↓
Build --no-restore
   ↓
Test --no-build
```

Cuando la validación termina correctamente sobre `main`, se ejecuta un segundo job:

```text
Build y Push Docker
```

Este construye la imagen Docker y la publica en GitHub Container Registry (GHCR).

El job de publicación depende del job de validación mediante `needs` y no se ejecuta en Pull Requests.

### Evidencia de ejecución exitosa en main

Se verificó la ejecución del workflow correspondiente al commit:

```text
160d2eb - feat: completa persistencia, Kubernetes, Helm, logging y CI
```

Resultado:

```text
Validación             ✅
Build y Push Docker    ✅
Estado general         Success
```

### Evidencia de fallo y recuperación del CI

Para comprobar el comportamiento del pipeline ante errores se creó el Pull Request `#1` desde la rama:

```text
evidencia-ci-fallo
```

Primero se introdujo intencionalmente una prueba fallida:

```csharp
Assert.True(false);
```

Commit:

```text
5a966da - test: provoca fallo intencional para evidencia CI
```

Resultado:

```text
CI / Validación        ❌ Failing
Build y Push Docker    ⏭️ Skipped
```

Posteriormente se corrigió la prueba:

```csharp
Assert.True(true);
```

Commit:

```text
af31359 - test: corrige fallo intencional de CI
```

Resultado:

```text
CI / Validación        ✅ Successful
Build y Push Docker    ⏭️ Skipped
All checks have passed
```

Esto demuestra que el pipeline detecta una regresión, bloquea la continuación del proceso y vuelve a estado exitoso después de corregir el problema.

## Seguridad

La configuración sensible se gestiona mediante Secrets y variables de entorno.

No se almacenan contraseñas reales de PostgreSQL directamente en el repositorio. Para las validaciones locales de Helm se utiliza un valor demostrativo mediante:

```bash
--set secret.postgresPassword=clave-prueba
```
Autorecuperación:
Se eliminó manualmente un Pod del Deployment y Kubernetes creó automáticamente
una nueva réplica para mantener la cantidad declarada.

Escalado:
El Deployment fue modificado de 2 a 3 réplicas y se verificaron tres Pods
simultáneamente en estado Running.

Persistencia:
Se eliminó postgres-0 y el StatefulSet lo recreó utilizando el mismo PVC,
manteniendo los datos almacenados.

Correlación en Seq:
Los logs incorporan las propiedades requestId y PodName.
La búsqueda:
RequestPath = '/api/v1/cuentas' and PodName is not null
permitió comprobar solicitudes procesadas por múltiples réplicas.

Réplicas observadas:
- apicuentas-5c5dcc578-52thn
- apicuentas-5c5dcc578-tjrsx
- apicuentas-5c5dcc578-w5qnx
kubectl port-forward -n apicuentas service/postgres 5433:5432

ConnectionStrings__PostgreSQL="Host=localhost;Port=5433;Database=apicuentas;Username=apicuentas;Password=<PASSWORD>" \
dotnet ef database update \
  --project ApiCuentas.Infrastructure/ApiCuentas.Infrastructure.csproj \
  --startup-project ApiCuentas.csproj