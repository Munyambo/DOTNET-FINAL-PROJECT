# One image for the whole app: the API also serves the built React site.

# 1. Build the React site
FROM node:24-slim AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
RUN npm run build

# 2. Build the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/RMSWebApi/RMSWebApi.csproj RMSWebApi/
RUN dotnet restore RMSWebApi/RMSWebApi.csproj
COPY backend/RMSWebApi/ RMSWebApi/
RUN dotnet publish RMSWebApi/RMSWebApi.csproj --configuration Release --no-restore --output /app

# 3. The small image that actually runs
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist ./wwwroot
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "RMSWebApi.dll"]
