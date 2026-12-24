BitCart 🛒

BitCart is a headless commerce application built using ASP.NET Core Minimal APIs. The project is designed to explore backend development, RESTful API design, database management, authentication, containerization, and automated CI/CD using industry-standard practices.

Tech Stack

• C# / .NET 11
• ASP.NET Core Minimal APIs
• Entity Framework Core
• SQL Server & SQLite (Multi-Database Architecture)
• ASP.NET Core Identity
• xUnit & SQLite In-Memory (Integration Testing)
• Swagger / OpenAPI
• Docker & Docker Compose
• GitHub Actions & GitHub Container Registry (ghcr.io)

Database Architecture

BitCart supports a multi-database setup configured via the DatabaseProvider environment variable:
• SQL Server (Default): Configured for full-featured local development and multi-container setups.
• SQLite (DatabaseProvider=Sqlite): Designed for lightweight, single-container cloud hosting (such as AWS t3.micro instances) where running a separate database container is too resource-heavy.

Features


Product Catalog

• Retrieve all products
• Retrieve a product by ID

Shopping Cart

• Create guest shopping carts
• Add products and update quantities
• Retrieve cart details
• Calculate cart totals using current product prices
• Validate products before adding them
• Secure guest-cart ownership using tokens

Order Management

• Place orders from existing carts
• Preserve product prices at order creation
• Clear cart after successful order placement
• Validate cart ownership
• Create orders with Pending status

Authentication & Authorization

• User registration and login using ASP.NET Core Identity
• Bearer token authentication
• Protected order endpoints
• Guest cart claiming during checkout

Project Structure

text
.github/
  workflows/
    ci.yml
    docker-publish.yml
BitCart.Api/
  Data/
  Dtos/
  Endpoints/
  Models/
  Services/
  Migrations/
  SeedData/
BitCart.Tests/
  Integration tests
  Test database configuration
Dockerfile
docker-compose.yml
docker-compose.prod.yml
docker-compose.sqlite.yml
.env.example
Use code with caution.

Getting Started


Option A: Run with Docker (Recommended)

You can run BitCart in containers without installing the .NET 11 SDK or SQL Server LocalDB.

1. Configure Environment Variables

Copy .env.example to .env and configure your environment settings:
bash
cp .env.example .env
Use code with caution.

2. Start the Containers

• Lightweight Single-Container Deployment (SQLite):
Ideal for low-memory cloud environments like AWS t3.micro (sets DatabaseProvider=Sqlite and runs without a separate SQL Server container):bash
docker compose -f docker-compose.sqlite.yml up -d
Use code with caution.
• Full Multi-Container Deployment (SQL Server - Pre-built Image):
Uses the pre-built image from GitHub Container Registry:bash
docker compose -f docker-compose.prod.yml up -d
Use code with caution.
• Full Multi-Container Deployment (SQL Server - Build Locally):bash
docker compose up -d --build
Use code with caution.
On startup, the API automatically prepares the database, applies Entity Framework Core migrations, and seeds 100 sample master products.
• API Base URL: http://localhost:8080
• Swagger UI: http://localhost:8080/swagger (enabled when ASPNETCORE_ENVIRONMENT=Development)

Option B: Run Locally Without Docker


Prerequisites

• .NET 11 SDK
• SQL Server LocalDB (or SQLite if overriding DatabaseProvider=Sqlite)
• Visual Studio or VS Code

1. Clone the repository

bash
git clone https://github.com/swarna-codes/bitcart.git
Use code with caution.

2. Configure the database

Update the connection string in:
text
BitCart.Api/appsettings.json
Use code with caution.

3. Apply database migrations

bash
cd BitCart.Api
dotnet ef database update
Use code with caution.

4. Run the application

bash
dotnet run
Use code with caution.
Open the Swagger UI using the URL configured for your development environment.

Running Tests

From the BitCart.Tests directory:
bash
dotnet test
Use code with caution.

Generate Code Coverage

bash
dotnet test --collect:"XPlat Code Coverage"
Use code with caution.
Generate an HTML report using ReportGenerator:
bash
reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html
Use code with caution.
Open:
text
coveragereport/index.html
Use code with caution.

Testing

BitCart includes automated integration tests covering:
• Product API endpoints
• Shopping cart operations
• Cart ownership validation
• Order placement
• Authentication and authorization
Tests use SQLite in-memory databases to avoid modifying the development database.

Future Enhancements

• Payment integration
• Inventory management
• Order lifecycle management
• Discounts and tax calculations
• Improved centralized error handling

Project Status

MVP development in progress. Current test results:
• 47 tests passing
• Approximately 89% code coverage

Purpose

BitCart is a personal learning project focused on building maintainable, secure, and testable backend applications using modern .NET technologies.
