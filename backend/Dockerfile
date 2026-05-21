FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copy project + NuGet.config first so layer caching kicks in on code-only changes
COPY ["TechDigest.Api/TechDigest.Api.csproj", "TechDigest.Api/"]
COPY ["TechDigest.Api/NuGet.config", "TechDigest.Api/"]

# Restore using only the pinned NuGet.config (public nuget.org only)
RUN dotnet restore "TechDigest.Api/TechDigest.Api.csproj" \
    --configfile "TechDigest.Api/NuGet.config"

# Now copy the rest of the source
COPY . .

# Publish (no re-restore — we already restored above)
WORKDIR "/src/TechDigest.Api"
RUN dotnet publish "TechDigest.Api.csproj" \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "TechDigest.Api.dll"]
