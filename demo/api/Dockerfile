# The build context is the repository root, because the demo references the library as a project:
#   docker build -f demo/api/Dockerfile -t demo-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY src/NextDotnet.ServerActions/ src/NextDotnet.ServerActions/
COPY demo/api/ demo/api/
RUN dotnet publish demo/api -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
# The platform tells the container which port to listen on.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Demo.Api.dll"]
