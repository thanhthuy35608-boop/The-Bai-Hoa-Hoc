# ==============================================================================
# Multi-stage Dockerfile — Đấu Trí Thẻ Bài Hóa Học (Hóa Học Chiến Thuật V2.2)
# Build React/Vite frontend + ASP.NET Core 10 WebApi + SignalR + SQLite
# Sẵn sàng deploy 24/7 trên Render.com, Railway, Fly.io (không cần ngrok)
# ==============================================================================

# Stage 1: Build Frontend React + TypeScript (Vite -> ../ChemistryCardGame.WebApi/wwwroot)
FROM node:22-alpine AS client-build
WORKDIR /work/src/ChemistryCardGame.Client

COPY src/ChemistryCardGame.Client/package.json src/ChemistryCardGame.Client/package-lock.json ./
RUN npm ci

COPY src/ChemistryCardGame.Client/ ./
RUN npm run build

# Stage 2: Build & Publish Backend ASP.NET Core 10
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server-build
WORKDIR /src

COPY ChemistryCardGame.sln ./
COPY src/ChemistryCardGame.Contracts/ChemistryCardGame.Contracts.csproj src/ChemistryCardGame.Contracts/
COPY src/ChemistryCardGame.Core/ChemistryCardGame.Core.csproj src/ChemistryCardGame.Core/
COPY src/ChemistryCardGame.Application/ChemistryCardGame.Application.csproj src/ChemistryCardGame.Application/
COPY src/ChemistryCardGame.Infrastructure/ChemistryCardGame.Infrastructure.csproj src/ChemistryCardGame.Infrastructure/
COPY src/ChemistryCardGame.WebApi/ChemistryCardGame.WebApi.csproj src/ChemistryCardGame.WebApi/
RUN dotnet restore src/ChemistryCardGame.WebApi/ChemistryCardGame.WebApi.csproj

COPY src/ChemistryCardGame.Contracts/ src/ChemistryCardGame.Contracts/
COPY src/ChemistryCardGame.Core/ src/ChemistryCardGame.Core/
COPY src/ChemistryCardGame.Application/ src/ChemistryCardGame.Application/
COPY src/ChemistryCardGame.Infrastructure/ src/ChemistryCardGame.Infrastructure/
COPY src/ChemistryCardGame.WebApi/ src/ChemistryCardGame.WebApi/

RUN rm -rf src/ChemistryCardGame.WebApi/wwwroot
COPY --from=client-build /work/src/ChemistryCardGame.WebApi/wwwroot src/ChemistryCardGame.WebApi/wwwroot

RUN dotnet publish src/ChemistryCardGame.WebApi/ChemistryCardGame.WebApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# Stage 3: Minimal Runtime Image (.NET 10 ASP.NET Core)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=server-build /app/publish ./
COPY data/ ./data/
RUN mkdir -p /app/storage/saves

# Xóa ASPNETCORE_HTTP_PORTS mặc định để Program.cs tự động bind chính xác biến PORT do Render/Railway cấp
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS="" \
    PORT=8080 \
    GameData__DataDirectory=/app/data \
    GameData__SavesDirectory=/app/storage/saves \
    ConnectionStrings__DefaultConnection="Data Source=/app/storage/chemistry_nhom2.db"

EXPOSE 8080
ENTRYPOINT ["dotnet", "ChemistryCardGame.WebApi.dll"]
