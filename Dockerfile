FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY src/LoanCar.Domain/LoanCar.Domain.csproj src/LoanCar.Domain/
COPY src/LoanCar.Application/LoanCar.Application.csproj src/LoanCar.Application/
COPY src/LoanCar.Infrastructure/LoanCar.Infrastructure.csproj src/LoanCar.Infrastructure/
COPY src/LoanCar.Console/LoanCar.Console.csproj src/LoanCar.Console/
RUN dotnet restore src/LoanCar.Console/LoanCar.Console.csproj

COPY src/ src/
RUN dotnet publish src/LoanCar.Console/LoanCar.Console.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:9.0 AS runtime
WORKDIR /app

LABEL org.opencontainers.image.title="LoanCar Console" \
      org.opencontainers.image.description="Console car sharing mini-project packaged with a multi-stage .NET Docker build" \
      org.opencontainers.image.version="1.0"

COPY --from=build /app/publish .

VOLUME ["/app/data"]
HEALTHCHECK --interval=30s --timeout=3s CMD dotnet LoanCar.Console.dll --health || exit 1
ENTRYPOINT ["dotnet", "LoanCar.Console.dll"]
