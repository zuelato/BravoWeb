FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY BravoWeb/BravoWeb.csproj BravoWeb/
RUN dotnet restore BravoWeb/BravoWeb.csproj
COPY BravoWeb/ BravoWeb/
RUN dotnet publish BravoWeb/BravoWeb.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DatabaseProvider=PostgreSQL
EXPOSE 8080
ENTRYPOINT ["dotnet", "BravoWeb.dll"]
