# Etapa 1: build (SDK completo e pesado; só existe durante o build)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia só o .csproj antes: o restore fica em cache enquanto as dependências não mudam
COPY *.csproj ./
RUN dotnet restore

COPY . ./
# O appsettings.json real nunca vai pro Git; usamos o Example como base.
# Os segredos chegam por variável de ambiente na hora de rodar.
RUN cp appsettings.Example.json appsettings.json
RUN dotnet publish -c Release -o /app/publish --no-restore

# Etapa 2: runtime (imagem leve, só o necessário para executar)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
ENV ASPNETCORE_ENVIRONMENT=Production
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SimuladorFinanciamentoApi.dll"]