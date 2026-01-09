

# ==========================
# 🔧 Build Stage
# ==========================
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution
COPY ShinseiTraceabilitySystemApi.slnx ./

# Copy all project files referenced by the solution (for restore)
COPY ShinseiTraceabilitySystemApi.Application/*.csproj ./ShinseiTraceabilitySystemApi.Application/
COPY ShinseiTraceabilitySystemApi.Domain/*.csproj ./ShinseiTraceabilitySystemApi.Domain/
COPY ShinseiTraceabilitySystemApi.Infrastructure/*.csproj ./ShinseiTraceabilitySystemApi.Infrastructure/
COPY ShinseiTraceabilitySystemApi.WebApi/*.csproj ./ShinseiTraceabilitySystemApi.WebApi/

# Restore
RUN dotnet restore ./ShinseiTraceabilitySystemApi.slnx

# Copy the rest
COPY . .

# Publish
WORKDIR /src/ShinseiTraceabilitySystemApi.WebApi
RUN dotnet publish -c Release -o /app/publish


# ==========================
# 🚀 Runtime Stage
# ==========================
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080

ENTRYPOINT ["dotnet", "ShinseiTraceabilitySystemApi.WebApi.dll"]