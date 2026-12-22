\# BitCart 🛒



BitCart is a headless commerce application built using ASP.NET Core Minimal APIs.



The project is designed to explore backend development, RESTful API design, database management, authentication, and automated testing using industry-standard practices.



\## Tech Stack



\- C# / .NET 11

\- ASP.NET Core Minimal APIs

\- Entity Framework Core

\- SQL Server

\- ASP.NET Core Identity

\- xUnit

\- SQLite In-Memory (Integration Testing)

\- Swagger / OpenAPI



\## Features



\### Product Catalog

\- Retrieve all products

\- Retrieve a product by ID



\### Shopping Cart

\- Create guest shopping carts

\- Add products and update quantities

\- Retrieve cart details

\- Calculate cart totals using current product prices

\- Validate products before adding them

\- Secure guest-cart ownership using tokens



\### Order Management

\- Place orders from existing carts

\- Preserve product prices at order creation

\- Clear cart after successful order placement

\- Validate cart ownership

\- Create orders with Pending status



\### Authentication \& Authorization

\- User registration and login using ASP.NET Core Identity

\- Bearer token authentication

\- Protected order endpoints

\- Guest cart claiming during checkout



\## Project Structure



&#x20;   BitCart.Api/

&#x20;     Data/

&#x20;     Dtos/

&#x20;     Endpoints/

&#x20;     Models/

&#x20;     Services/

&#x20;     Migrations/



&#x20;   BitCart.Tests/

&#x20;     Integration tests

&#x20;     Test database configuration



\## Getting Started



\### Prerequisites



\- .NET 11 SDK

\- SQL Server LocalDB

\- Visual Studio or VS Code



\### 1. Clone the repository



&#x20;   git clone https://github.com/swarna-codes/bitcart.git



\### 2. Configure the database



Update the connection string in:



&#x20;   BitCart.Api/appsettings.json



\### 3. Apply database migrations



&#x20;   cd BitCart.Api

&#x20;   dotnet ef database update



\### 4. Run the application



&#x20;   dotnet run



Open the Swagger UI using the URL configured for your development environment.



\## Running Tests



From the BitCart.Tests directory:



&#x20;   dotnet test



\### Generate Code Coverage



&#x20;   dotnet test --collect:"XPlat Code Coverage"



Generate an HTML report using ReportGenerator:



&#x20;   reportgenerator -reports:"TestResults/\*\*/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:Html



Open:



&#x20;   coveragereport/index.html



\## Testing



BitCart includes automated integration tests covering:



\- Product API endpoints

\- Shopping cart operations

\- Cart ownership validation

\- Order placement

\- Authentication and authorization



Tests use SQLite in-memory databases to avoid modifying the development database.



\## Future Enhancements



\- Payment integration

\- Inventory management

\- Order lifecycle management

\- Discounts and tax calculations

\- Improved centralized error handling

\- CI/CD pipeline integration



\## Project Status



MVP development in progress.



Current test results:

\- 47 tests passing

\- Approximately 89% code coverage



\## Purpose



BitCart is a personal learning project focused on building maintainable, secure, and testable backend applications using modern .NET technologies.

