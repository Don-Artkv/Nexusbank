FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app
COPY src/NexusBank.Domain/*.csproj   src/NexusBank.Domain/
COPY src/NexusBank.Data/*.csproj     src/NexusBank.Data/
COPY src/NexusBank.Services/*.csproj src/NexusBank.Services/
COPY src/NexusBank.Web/*.csproj      src/NexusBank.Web/
RUN dotnet restore src/NexusBank.Web/NexusBank.Web.csproj
COPY src/ ./src/
RUN dotnet publish src/NexusBank.Web/NexusBank.Web.csproj -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet","NexusBank.Web.dll"]
