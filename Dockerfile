# Build stage: restore and publish the app with the full .NET SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the project file first so the package restore layer is cached between builds
COPY CoWorkingHub.csproj ./
RUN dotnet restore CoWorkingHub.csproj

COPY . ./
RUN dotnet publish CoWorkingHub.csproj -c Release -o /app/publish --no-restore

# Runtime stage: only the ASP.NET Core runtime and the published output
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Run as the non-root user that the official .NET images provide
USER $APP_UID

ENTRYPOINT ["dotnet", "CoWorkingHub.dll"]
