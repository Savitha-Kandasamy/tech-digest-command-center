FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["TechDigest.Api/TechDigest.Api.csproj", "TechDigest.Api/"]
RUN dotnet restore "TechDigest.Api/TechDigest.Api.csproj" --source https://api.nuget.org/v3/index.json
COPY . .
WORKDIR "/src/TechDigest.Api"
RUN dotnet publish "TechDigest.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TechDigest.Api.dll"]
