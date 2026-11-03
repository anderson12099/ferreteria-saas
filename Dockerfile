# Imagen de la API para Docker o Vercel (P8 §2). Se usa al desplegar; en local basta dotnet run.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY global.json Directory.Build.props ./
COPY src/ src/
RUN dotnet restore src/Ferreteria.Api/Ferreteria.Api.csproj
RUN dotnet publish src/Ferreteria.Api/Ferreteria.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled
WORKDIR /app
COPY --from=build /app .
# La imagen corre sin privilegios: puerto 8080 (en Vercel, definir PORT=8080 si hace falta).
ENV PORT=8080 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ferreteria.Api.dll"]
