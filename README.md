# Onnex Router

A reverse proxy management application built with ASP.NET Core and YARP (Yet Another Reverse Proxy). This project provides a web API for dynamically configuring and managing reverse proxy routes and clusters, with a database backend for persistence.

## Introduction

The Onnex Router is designed to simplify the management of reverse proxy configurations in microservices architectures. It allows administrators to create, update, and monitor routes and clusters through a REST API, with automatic reloading of the proxy configuration without downtime. The application uses YARP for high-performance proxying and Entity Framework Core for data persistence.

Key features:
- Dynamic route and cluster management
- Health check configuration
- Load balancing policies
- CORS and authorization policies
- Audit logging
- Swagger/OpenAPI documentation

## Getting Started

### Prerequisites
- .NET 9.0 SDK
- SQL Server or another EF Core supported database
- Docker (optional, for containerized deployment)

### Installation
1. Clone the repository:
   ```bash
   git clone https://github.com/your-repo/onnex-router.git
   cd onnex-router
   ```

2. Restore dependencies:
   ```bash
   dotnet restore
   ```

3. Update the database:
   ```bash
   dotnet ef database update
   ```

4. Run the application:
   ```bash
   dotnet run --project src/RouterProxyManager/RouterProxyManager.csproj
   ```

The application will start on `https://localhost:7054` (or `http://localhost:5219`).

### Configuration
- Update `appsettings.json` for database connection strings, CORS policies, and other settings.
- Environment variables can override configuration values.

### API Usage
- Access Swagger UI at `https://localhost:7054/swagger`
- Use the API endpoints to manage routes (`/api/Routers`), clusters (`/api/Clusters`), and sync configurations (`/api/RouteSync`).

## Build and Test

### Build
```bash
dotnet build
```

### Run Tests
```bash
dotnet test
```

### Docker
A `docker-compose.yml` and `Dockerfile` are provided for containerized deployment.

## Architecture

- **Backend**: ASP.NET Core Web API
- **Reverse Proxy**: YARP
- **Database**: Entity Framework Core with SQL Server
- **Authentication**: JWT Bearer tokens (configurable)
- **CI/CD**: Azure Pipelines (see `azure-pipelines.yml`)

## Contribute

Contributions are welcome! Please follow these steps:
1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests
5. Submit a pull request

For more information on contributing to .NET projects, see the [ASP.NET Core contribution guidelines](https://github.com/dotnet/aspnetcore/blob/main/CONTRIBUTING.md).

## License

This project is licensed under the MIT License - see the LICENSE file for details.