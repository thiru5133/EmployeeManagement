# ── Stage 1: Restore & Build ──────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution-wide props and project file first for Docker layer caching
COPY Directory.Build.props .editorconfig ./
COPY EmployeeManagement.API/EmployeeManagement.API.csproj EmployeeManagement.API/
RUN dotnet restore EmployeeManagement.API/EmployeeManagement.API.csproj

# Copy API source and publish without an OS-specific apphost binary
COPY EmployeeManagement.API/ EmployeeManagement.API/
WORKDIR /src/EmployeeManagement.API
RUN dotnet publish EmployeeManagement.API.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ── Stage 2: Minimal Runtime Image ────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Run as the built-in non-root user (security best practice)
USER $APP_UID

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "EmployeeManagement.API.dll"]
