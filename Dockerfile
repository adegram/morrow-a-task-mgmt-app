FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Taskflow.csproj ./
RUN dotnet restore Taskflow.csproj
COPY . ./
RUN dotnet publish Taskflow.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
RUN mkdir -p /app/data && chown -R $APP_UID:$APP_UID /app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV TASKFLOW_DB=/app/data/taskflow.db
EXPOSE 8080
VOLUME ["/app/data"]
USER $APP_UID
ENTRYPOINT ["dotnet", "Taskflow.dll"]
