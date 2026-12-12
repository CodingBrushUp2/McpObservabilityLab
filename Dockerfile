FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Lab.Server/Lab.Server.csproj src/Lab.Server/
RUN dotnet restore src/Lab.Server/Lab.Server.csproj
COPY src/Lab.Server/ src/Lab.Server/
RUN dotnet publish src/Lab.Server/Lab.Server.csproj -c Release -o /app --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Lab.Server.dll"]
