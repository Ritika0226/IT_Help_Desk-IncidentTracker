FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ITHelpDesk.sln ./
COPY backend/ITHelpDesk.Domain/ITHelpDesk.Domain.csproj backend/ITHelpDesk.Domain/
COPY backend/ITHelpDesk.Application/ITHelpDesk.Application.csproj backend/ITHelpDesk.Application/
COPY backend/ITHelpDesk.Infrastructure/ITHelpDesk.Infrastructure.csproj backend/ITHelpDesk.Infrastructure/
COPY backend/ITHelpDesk.API/ITHelpDesk.API.csproj backend/ITHelpDesk.API/
COPY backend/ITHelpDesk.Tests/ITHelpDesk.Tests.csproj backend/ITHelpDesk.Tests/

RUN dotnet restore backend/ITHelpDesk.API/ITHelpDesk.API.csproj

COPY . .
RUN dotnet publish backend/ITHelpDesk.API/ITHelpDesk.API.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

RUN mkdir -p /app/storage /app/logs && chown -R app:app /app/storage /app/logs
USER app

ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080

ENTRYPOINT ["dotnet", "ITHelpDesk.API.dll"]
