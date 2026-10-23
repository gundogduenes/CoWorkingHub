# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, so this layer is cached
COPY CoWorkingHub.csproj ./
RUN dotnet restore CoWorkingHub.csproj

COPY . ./
RUN dotnet publish CoWorkingHub.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Upload folder, writable by the app user
RUN mkdir -p /app/wwwroot/uploads && chown $APP_UID /app/wwwroot/uploads

# Non-root user of the .NET image
USER $APP_UID

ENTRYPOINT ["dotnet", "CoWorkingHub.dll"]
