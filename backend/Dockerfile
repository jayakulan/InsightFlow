FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY InsightFlow.sln ./
COPY src/InsightFlow.Domain/InsightFlow.Domain.csproj src/InsightFlow.Domain/
COPY src/InsightFlow.Application/InsightFlow.Application.csproj src/InsightFlow.Application/
COPY src/InsightFlow.Infrastructure/InsightFlow.Infrastructure.csproj src/InsightFlow.Infrastructure/
COPY src/InsightFlow.API/InsightFlow.API.csproj src/InsightFlow.API/
COPY tests/InsightFlow.UnitTests/InsightFlow.UnitTests.csproj tests/InsightFlow.UnitTests/

RUN dotnet restore

COPY . .
RUN dotnet publish src/InsightFlow.API/InsightFlow.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "InsightFlow.API.dll"]
