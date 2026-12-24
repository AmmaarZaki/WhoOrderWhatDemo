# The Angular app and the API ship together, so the browser only ever talks to one origin.
FROM node:24-alpine AS ui
WORKDIR /ui
COPY src/WhoOrderWhat.Client/WhoOrderWhatUI/package*.json ./
RUN npm ci --no-audit --no-fund
COPY src/WhoOrderWhat.Client/WhoOrderWhatUI/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /app
COPY src/WhoOrderWhat.Client/*.csproj src/WhoOrderWhat.Client/
COPY src/WhoOrderWhat.DataAccess/*.csproj src/WhoOrderWhat.DataAccess/
COPY src/WhoOrderWhat.Repository/*.csproj src/WhoOrderWhat.Repository/
COPY src/WhoOrderWhat.Service/*.csproj src/WhoOrderWhat.Service/
COPY src/WhoOrderWhat.Shared/*.csproj src/WhoOrderWhat.Shared/
COPY src/WhoOrderWhat.WebApi/*.csproj src/WhoOrderWhat.WebApi/
RUN dotnet restore src/WhoOrderWhat.WebApi
COPY src/ src/
RUN dotnet publish src/WhoOrderWhat.WebApi -c Release -o /publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /publish ./
COPY --from=ui /ui/dist/WhoOrderWhatUI/browser ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "WhoOrderWhat.WebApi.dll"]
