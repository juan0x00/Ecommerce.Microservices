FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/

RUN dotnet restore "src/Services/Notifications/Ecommerce.Notifications.Api/Ecommerce.Notifications.Api.csproj"
RUN dotnet publish "src/Services/Notifications/Ecommerce.Notifications.Api/Ecommerce.Notifications.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["dotnet", "Ecommerce.Notifications.Api.dll"]
