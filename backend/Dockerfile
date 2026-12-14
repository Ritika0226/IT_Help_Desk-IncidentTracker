FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ITHelpDesk.sln ./
COPY ITHelpDesk.Domain/ITHelpDesk.Domain.csproj ITHelpDesk.Domain/
COPY ITHelpDesk.Application/ITHelpDesk.Application.csproj ITHelpDesk.Application/
COPY ITHelpDesk.Infrastructure/ITHelpDesk.Infrastructure.csproj ITHelpDesk.Infrastructure/
COPY ITHelpDesk.API/ITHelpDesk.API.csproj ITHelpDesk.API/
COPY ITHelpDesk.Tests/ITHelpDesk.Tests.csproj ITHelpDesk.Tests/

RUN dotnet restore ITHelpDesk.API/ITHelpDesk.API.csproj

COPY . .
RUN dotnet publish ITHelpDesk.API/ITHelpDesk.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

RUN mkdir -p /app/storage /app/logs && chown -R app:app /app/storage /app/logs
USER app

ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080

ENTRYPOINT ["dotnet", "ITHelpDesk.API.dll"]
