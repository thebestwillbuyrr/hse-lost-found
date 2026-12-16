# SDK и runtime закреплены по версии и digest (те же образы, что в учебном каркасе S08).
FROM mcr.microsoft.com/dotnet/sdk:10.0.401@sha256:e70cdb7f80b0348f5cb85f19a8f670fca061f033d57eed12fa003d58b0e06317 AS build
WORKDIR /source

COPY global.json ./
COPY src/LostFound.Api/LostFound.Api.csproj src/LostFound.Api/
RUN dotnet restore src/LostFound.Api/LostFound.Api.csproj

COPY src/LostFound.Api/ src/LostFound.Api/
RUN dotnet publish src/LostFound.Api/LostFound.Api.csproj --configuration Release --no-restore --output /app -p:UseAppHost=false

RUN rm -f /app/appsettings.Development.json

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled@sha256:b0d2fb5222beaf8dd6501192a8cafbef42a04fcfcc72602ecd4c4e756aacc2fb AS runtime
ARG BUILD_REVISION=unrecorded
LABEL org.opencontainers.image.title="lost-found" \
      org.opencontainers.image.revision="$BUILD_REVISION"
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "LostFound.Api.dll"]
