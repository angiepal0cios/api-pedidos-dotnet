FROM mcr.microsoft.com/dotnet/sdk:10.0.405-noble AS build
WORKDIR /app
COPY global.json Directory.Build.props ./
COPY src/Pedidos.Api/Pedidos.Api.csproj src/Pedidos.Api/packages.lock.json src/Pedidos.Api/
RUN dotnet restore src/Pedidos.Api --locked-mode
COPY src/ src/
RUN dotnet publish src/Pedidos.Api -c Release --no-restore -o /publicado

# Imagen mínima: sin consola ni gestor de paquetes, y corre con un usuario sin privilegios.
# La variante "extra" incluye ICU, que el cliente de SQL Server necesita.
FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled-extra
WORKDIR /app
COPY --from=build /publicado .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Pedidos.Api.dll"]
