# 1. Build stage using the .NET 11.0 SDK
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# 2. Copy the project file and restore dependencies
COPY ["BitCart.Api/BitCart.Api.csproj", "BitCart.Api/"]
RUN dotnet restore "BitCart.Api/BitCart.Api.csproj"

# 3. Copy the remaining source code, build, and publish
COPY . .
WORKDIR "/src/BitCart.Api"
RUN dotnet publish "BitCart.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# 4. Runtime stage using the lightweight ASP.NET 11.0 image
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "BitCart.Api.dll"]