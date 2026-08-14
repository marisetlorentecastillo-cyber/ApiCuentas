# Etapa 1: utiliza el SDK completo para restaurar y compilar la solución.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia primero los archivos de proyecto para aprovechar la caché de Docker.
COPY ["ApiCuentas.csproj", "./"]
COPY ["ApiCuentas.Domain/ApiCuentas.Domain.csproj", "ApiCuentas.Domain/"]
COPY ["ApiCuentas.Application/ApiCuentas.Application.csproj", "ApiCuentas.Application/"]
COPY ["ApiCuentas.Infrastructure/ApiCuentas.Infrastructure.csproj", "ApiCuentas.Infrastructure/"]

# Descarga y restaura las dependencias del proyecto.
RUN dotnet restore "ApiCuentas.csproj"

# Copia el resto del código fuente dentro de la imagen de compilación.
COPY . .

# Publica la API en modo Release, lista para ejecutarse.
RUN dotnet publish "ApiCuentas.csproj" \
    --configuration Release \
    --output /app/publish \
    --no-restore

# Etapa 2: utiliza únicamente el runtime de ASP.NET.
# Esta imagen final es más liviana porque no contiene el SDK ni el código fuente.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Configura la API para escuchar en todas las interfaces por el puerto 8080.
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Copia solamente los archivos publicados desde la etapa de compilación.
COPY --from=build /app/publish .

# Ejecuta el contenedor con el usuario no privilegiado incluido en la imagen.
USER app

# Inicia la API cuando arranca el contenedor.
ENTRYPOINT ["dotnet", "ApiCuentas.dll"]