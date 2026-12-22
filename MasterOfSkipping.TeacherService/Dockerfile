FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY MasterOfSkipping.Shared/ MasterOfSkipping.Shared/
COPY MasterOfSkipping.TeacherService/ MasterOfSkipping.TeacherService/

RUN dotnet publish MasterOfSkipping.TeacherService \
    -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0

USER root

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app

COPY --from=build /app/publish .

USER app

EXPOSE 8080

ENTRYPOINT ["dotnet", "MasterOfSkipping.TeacherService.dll"]