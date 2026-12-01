ARG SDK_IMAGE
ARG RUNTIME_IMAGE

FROM ${SDK_IMAGE} AS build
USER root
WORKDIR /source
COPY ["global.json", "Directory.Build.props", "Directory.Packages.props", "NuGet.config", "./"]
COPY ["src/BookCatalogue/BookCatalogue.csproj", "src/BookCatalogue/"]
RUN dotnet restore src/BookCatalogue/BookCatalogue.csproj
COPY src/BookCatalogue/ src/BookCatalogue/
RUN dotnet publish src/BookCatalogue/BookCatalogue.csproj --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM ${RUNTIME_IMAGE} AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "BookCatalogue.dll"]
