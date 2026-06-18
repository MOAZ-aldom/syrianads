FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WebApplication19/WebApplication19.csproj", "WebApplication19/"]
RUN dotnet restore "WebApplication19/WebApplication19.csproj"
COPY . .
WORKDIR "/src/WebApplication19"
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p wwwroot/uploads/ads wwwroot/uploads/profiles
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "WebApplication19.dll"]
