# BasyxDataService

Der **BasyxDataService** ist ein schlanker .NET 8 Web-API-Dienst, der Sensorzeitreihen aus InfluxDB ausliest, Kaffeemaschinen-Events (z. B. Brühvorgänge) erkennt und diese Informationen über eine BaSyx-AAS (Asset Administration Shell) verfügbar macht bzw. dort ein Predictive-Maintenance-Submodell aktualisiert.

Der Dienst ist für den Einsatz im Nachhaltigkeitslabor gedacht (DeLonghi-Kaffeemaschine, ESP32-Sensorbox, BaSyx-Docker-Umgebung, Keycloak-Realm `basyx`) und kann sowohl lokal als auch im Container betrieben werden.

---

## Inhalte

- [Architekturüberblick](#architekturüberblick)
- [Konfiguration (`appsettings*.json`)](#konfiguration-appsettingsjson)
- [REST-Endpunkte](#rest-endpunkte)
  - [AAS-Endpunkte (`/aas/...`)](#aas-endpunkte-aas)
  - [Metriken & Kaffee-Erkennung (`/api/metrics/...`)](#metriken--kaffee-erkennung-apimetrics)
  - [Monitor-API (`/api/monitor/...`)](#monitor-api-apimonitor)
  - [SensorData-API (`/SensorData/...`)](#sensordata-api-sensordata)
  - [Linked Segment Proxy (`/api/linkedsegmentproxy`)](#linked-segment-proxy-apilinkedsegmentproxy)
  - [Dev-only: Auth-Token](#dev-only-auth-token)
- [Lokaler Build & Start](#lokaler-build--start)
- [Docker Build & Run](#docker-build--run)
- [Bekannte Annahmen / Limitierungen](#bekannte-annahmen--limitierungen)

---

## Architekturüberblick

Der Dienst verbindet mehrere Komponenten:

- **InfluxDB 2.x**  
  - Bucket: z. B. `basyx`  
  - Measurement: `mqtt_consumer`  
  - Feld: `_value`  
  - Tag: `topic` (z. B. `esp32/temperature`)

- **BaSyx AAS Environment**  
  - Zugriff auf Submodelle und Properties über den internen `AasClient`.
  - Predictive-Maintenance-Submodell, in dem ein RUL-Wert (Remaining Useful Life) dekrementiert wird.

- **Keycloak**  
  - Realm: `basyx`  
  - Authentifizierung via `KeycloakTokenService` (Resource Owner Password Credentials), um AAS-Calls abzusichern.

- **CoffeeWorkflow / CoffeeMonitor**  
  - `CoffeeDetectionService`: erkennt Brühvorgänge anhand eines Temperaturverlaufs.
  - `CoffeeWorkflowService`: verbindet Kaffeedetektion mit einem AAS-Update des RUL-Werts.
  - `CoffeeMonitorService`: `BackgroundService`, der periodisch den Workflow ausführt, wenn aktiviert.

---

## Konfiguration (`appsettings*.json`)

Die Konfiguration erfolgt über **Options-Klassen** in `BasyxDataService.Settings` / `BasyxDataService.Models`.

> **Wichtig:**  
> - `appsettings.json` und `appsettings.Production.json` sollten nur **Platzhalter** enthalten.  
> - `appsettings.Development.json` mit echten Zugangsdaten ist in `.gitignore` eingetragen und wird nicht eingecheckt.  
> - Secrets (Tokens, Passwörter) sollten in produktiven Umgebungen über **Umgebungsvariablen** gesetzt werden.

---

### 1. InfluxDbSettings – Abschnitt `"InfluxDb"`

```jsonc
"InfluxDb": {
  "Url": "http://influxdb:8086",
  "Token": "<INFLUXDB_TOKEN_HERE>",
  "Org": "basyx",
  "Bucket": "basyx"
}
```

- `Url` – Basis-URL der InfluxDB 2-Instanz.
- `Token` – API-Token mit Lesezugriff auf den Bucket (und ggf. Schreibzugriff).
- `Org` – Influx-Organisation.
- `Bucket` – Bucket-Name (z. B. `basyx`).

---

### 2. KeycloakOptions – Abschnitt `"Keycloak"`

```jsonc
"Keycloak": {
  "Authority": "http://keycloak:8080/realms/basyx",
  "TokenEndpoint": "http://keycloak:8080/realms/basyx/protocol/openid-connect/token",
  "ClientId": "<KEYCLOAK_CLIENT_ID>",
  "ClientSecret": "<KEYCLOAK_CLIENT_SECRET_OR_EMPTY_FOR_PUBLIC_CLIENT>",
  "Username": "<KEYCLOAK_USERNAME>",
  "Password": "<KEYCLOAK_PASSWORD>"
}
```

- Wird vom `KeycloakTokenService` genutzt, um ein Access-Token zu holen.
- In produktiven Umgebungen sollten `Username`, `Password`, `ClientSecret`, `Token` **nicht in Git** liegen, sondern über Umgebungsvariablen gesetzt werden.

---

### 3. AasRepoSettings – Abschnitt `"AasRepository"`

```jsonc
"AasRepository": {
  "BaseUrl": "http://aas-env:8081"
}
```

- Basis-URL des BaSyx AAS/SM Repositories (`/submodels`, `/submodel-elements/...`).

---

### 4. PredictiveSettings – Abschnitt `"Predictive"`

```jsonc
"Predictive": {
  "SubmodelId": "https://admin-shell.io/idta/SubmodelTemplate/PredictiveMaintenance/1/0",
  "PropertyPath": "RemainingUsefulLifePrediction.RemainingUsfulLifeDateTime",
  "ClampAtZero": true
}
```

- `SubmodelId` – ID des Predictive-Maintenance-Submodells.
- `PropertyPath` – idShort-Pfad des Properties, das dekrementiert wird.
- `ClampAtZero` – wenn `true`, wird der Wert nicht unter 0 fallen gelassen.

---

### 5. MonitorSettings – Abschnitt `"Monitor"`

```jsonc
"Monitor": {
  "Enabled": false,
  "IntervalSeconds": 60,
  "WindowMinutes": 1,
  "Topic": "esp32/temperature",
  "MaxTemp": 60.0,
  "RiseDelta": 12.0,
  "UseSlope": false,
  "MinSlopeDegPerSec": 0.5,
  "SlopeWindowSeconds": 5
}
```

- Steuert das Verhalten des `CoffeeMonitorService`:
  - *Wann* ein Tick ausgeführt wird (`IntervalSeconds`).
  - *Welche Temperaturdaten* ausgewertet werden (`Topic`, `WindowMinutes`).
  - *Wann ein Brew gilt* (Schwellwerte für `MaxTemp`, `RiseDelta`, optional Steigung).

---

## REST-Endpunkte

### AAS-Endpunkte (`/aas/...`)

**Controller:** `AasController`  
**Route-Prefix:** `/aas`

| Methode | Route                        | Beschreibung                                                                                       |
|--------|------------------------------|----------------------------------------------------------------------------------------------------|
| GET    | `/aas/submodels/by-id`       | Holt ein Submodell anhand der **Klartext-ID** (`identifier`), ID wird intern Base64URL-encodiert. |
| GET    | `/aas/submodels/{idEncoded}` | Holt ein Submodell anhand der bereits Base64URL-encodeten ID.                                     |
| GET    | `/aas/property/string`       | Liest ein Property als **String/Raw JSON** (`submodelId`, `path`).                                |
| GET    | `/aas/property/double`       | Liest ein Property als **double** (`submodelId`, `path`).                                         |
| PUT    | `/aas/property/double`       | Setzt ein numerisches Property auf einen neuen `double`-Wert.                                     |

Beispiele:

```http
GET /aas/submodels/by-id?identifier=https://admin-shell.io/idta/SubmodelTemplate/PredictiveMaintenance/1/0

GET /aas/property/double?submodelId=...&path=RemainingUsefulLifePrediction.RemainingUsefulLife
```

---

### Metriken & Kaffee-Erkennung (`/api/metrics/...`)

**Controller:** `MetricsController`  
**Route-Prefix:** `/api/metrics`

| Methode | Route                              | Beschreibung                                                                                          |
|--------|-------------------------------------|-------------------------------------------------------------------------------------------------------|
| GET    | `/api/metrics/temperature`         | Liefert Temperaturwerte als CSV für ein Zeitfenster in Minuten.                                      |
| GET    | `/api/metrics/temperature/range`   | Liefert Temperaturwerte als CSV für einen absoluten Zeitraum (`start`, `end`).                       |
| GET    | `/api/metrics/coffee-made`         | Ermittelt, ob im Zeitfenster ein Brühvorgang erkannt wurde (nur Auswertung, kein AAS-Update).        |
| POST   | `/api/metrics/coffee-made/workflow`| **Kompletter Workflow**: Brew erkennen und bei Erfolg die RUL-Property im AAS dekrementieren.        |

Beispiel:

```http
GET /api/metrics/coffee-made?minutes=1&topic=esp32/temperature
```

Antwort:

```json
{
  "detected": true,
  "reason": "Peak=72.3°C, Min=24.1°C, Δ=48.2°C (Grenzen: Peak≥60, Δ≥12).",
  "peak": 72.3,
  "delta": 48.2
}
```

Workflow-Endpoint:

```http
POST /api/metrics/coffee-made/workflow?minutes=1&topic=esp32/temperature
```

Antwort:

```json
{
  "detected": true,
  "updated": true,
  "previous": 124.0,
  "current": 123.0,
  "reason": null
}
```

---

### Monitor-API (`/api/monitor/...`)

**Controller:** `MonitorController`  
**Route-Prefix:** `/api/monitor`

| Methode | Route              | Beschreibung                                                                              |
|--------|---------------------|-------------------------------------------------------------------------------------------|
| POST   | `/api/monitor/start`| Aktiviert den `CoffeeMonitorService` (periodische Checks gemäß `MonitorSettings`).       |
| POST   | `/api/monitor/stop` | Deaktiviert den Monitor.                                                                  |
| GET    | `/api/monitor/status`| Gibt Status (running, lastRunUtc, lastMessage) und aktuelle Monitor-Konfiguration zurück.|

Beispiel:

```http
GET /api/monitor/status
```

Antwort (Beispiel):

```json
{
  "running": true,
  "lastRunUtc": "2025-09-21T12:34:56Z",
  "lastMessage": "coffee detected; RUL 124 -> 123",
  "config": {
    "intervalSeconds": 60,
    "windowMinutes": 1,
    "topic": "esp32/temperature",
    "maxTemp": 60.0,
    "riseDelta": 12.0,
    "useSlope": false,
    "minSlopeDegPerSec": 0.5,
    "slopeWindowSeconds": 5
  }
}
```

---

### SensorData-API (`/SensorData/...`)

**Controller:** `SensorDataController`  
**Route-Prefix:** `/SensorData`

| Methode | Route                                   | Beschreibung                                                       |
|--------|------------------------------------------|--------------------------------------------------------------------|
| GET    | `/SensorData/temperature/latest`        | Liefert die letzte Temperaturmessung (Wert + ISO-8601-Zeitstempel).|
| GET    | `/SensorData/temperature/series`        | Liefert eine vorbereitete Zeitreihe als JSON-Array.               |
| POST   | `/SensorData/temperature/custom-query`  | Führt eine beliebige Flux-Query aus und gibt das Ergebnis als CSV-String in JSON zurück. |

Beispiel zurückgegebene Struktur (Serie):

```json
[
  {
    "RecordCount": 1,
    "StartTime": "2025-09-21T12:00:00Z",
    "EndTime": "2025-09-21T12:00:00Z",
    "Duration": 0,
    "SamplingInterval": 0,
    "SamplingRate": 0,
    "State": "OK",
    "LastUpdate": "2025-09-21T12:00:00Z",
    "value": 65.3
  }
]
```

---

### Linked Segment Proxy (`/api/linkedsegmentproxy`)

**Controller:** `LinkedSegmentProxyController`  
**Route:** `POST /api/linkedsegmentproxy`

- Erwartet im Body eine **Flux-Query** als `string`.
- Leitet die Query 1:1 an `POST /api/v2/query` von InfluxDB weiter.
- Gibt die Antwort (typischerweise CSV) unverändert zurück.

Beispiel-Body:

```text
from(bucket: "basyx")
  |> range(start: -5m)
  |> filter(fn: (r) => r._measurement == "mqtt_consumer")
  |> filter(fn: (r) => r._field == "value")
  |> filter(fn: (r) => r.topic == "esp32/temperature")
```

---

### Dev-only: Auth-Token

**Controller:** `AuthController` (optional, z. B. nur in Debug-Builds aktiv)  
**Route:** `GET /auth/token`

- Liefert ein Access-Token aus Keycloak basierend auf der Config in `Keycloak`.
- Dieser Endpunkt dient nur zum lokalen Testen und sollte in produktiven Umgebungen **deaktiviert** werden (z. B. über `#if DEBUG`).

---

## Lokaler Build & Start

Voraussetzungen:

- .NET SDK 8.0
- Zugriff auf InfluxDB, BaSyx AAS Environment und Keycloak (oder Dummy-Konfiguration für lokale Tests).

### 1. Pakete wiederherstellen

```bash
dotnet restore
```

### 2. Starten im Development-Modus

Im Projektordner:

```bash
dotnet run --project BasyxDataService/BasyxDataService.csproj
```

Standardmäßig lauscht der Dienst dann auf `http://localhost:<Port>` (Port aus `launchSettings.json` bzw. Konfiguration).

Swagger-UI ist unter:

```text
http://localhost:<Port>/swagger
```

erreichbar.

---

## Docker Build & Run

### 1. Dockerfile

Im Projekt liegt ein `Dockerfile` mit folgendem Aufbau (Kurzfassung):

```dockerfile
# --- Runtime base ---
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081
EXPOSE 7186

# --- Build stage ---
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["BasyxDataService.csproj", "./"]
RUN dotnet restore "./BasyxDataService.csproj"

COPY . .
RUN dotnet build "./BasyxDataService.csproj" -c $BUILD_CONFIGURATION -o /app/build

# --- Publish stage ---
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./BasyxDataService.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# --- Final image ---
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

ENTRYPOINT ["dotnet", "BasyxDataService.dll"]
```

### 2. Image bauen

Im Verzeichnis mit `Dockerfile`:

```bash
docker build -t basyx-dataservice .
```

### 3. Container starten (einfaches Beispiel)

```bash
docker run --rm \
  -e ASPNETCORE_ENVIRONMENT=Production \
  -e InfluxDb__Url=http://influxdb:8086 \
  -e InfluxDb__Token=<INFLUXDB_TOKEN> \
  -e InfluxDb__Org=basyx \
  -e InfluxDb__Bucket=basyx \
  -e Keycloak__Authority=http://keycloak:8080/realms/basyx \
  -e Keycloak__TokenEndpoint=http://keycloak:8080/realms/basyx/protocol/openid-connect/token \
  -e Keycloak__ClientId=curl-tester \
  -e Keycloak__Username=service \
  -e Keycloak__Password=service \
  -p 7186:8080 \
  basyx-dataservice
```

Erläuterungen:

- Das Image **exposed** 8080, 8081, 7186 – standardmäßig hört ASP.NET Core im Container auf `8080`.  
  Mit `-p 7186:8080` ist der Dienst von außen unter `http://localhost:7186` erreichbar.
- Konfigurationswerte (`InfluxDb__*`, `Keycloak__*`) überschreiben die Platzhalter in `appsettings.Production.json`.

### 4. Beispiel `docker-compose.yml` (Ausschnitt)

```yaml
services:
  basyx-dataservice:
    image: basyx-dataservice
    environment:
      ASPNETCORE_ENVIRONMENT: "Production"
      InfluxDb__Url: "http://influxdb:8086"
      InfluxDb__Token: "<INFLUXDB_TOKEN>"
      InfluxDb__Org: "basyx"
      InfluxDb__Bucket: "basyx"
      Keycloak__Authority: "http://keycloak:8080/realms/basyx"
      Keycloak__TokenEndpoint: "http://keycloak:8080/realms/basyx/protocol/openid-connect/token"
      Keycloak__ClientId: "curl-tester"
      Keycloak__Username: "service"
      Keycloak__Password: "service"
    ports:
      - "7186:8080"
    depends_on:
      - influxdb
      - keycloak
      - aas-env
```

---

## Bekannte Annahmen / Limitierungen

- Die Temperaturdaten werden in InfluxDB unter `measurement = "mqtt_consumer"`, `field = "value"` und einem `topic`-Tag gespeichert.
- Der Dienst verwendet eine globale CORS-Policy `"AllowAll"` (AnyOrigin/AnyHeader/AnyMethod) – für Labor- und Testumgebungen ok, für produktive Umgebungen sollte eine restriktivere Konfiguration gewählt werden.
- Der `KeycloakTokenService` nutzt den **Resource Owner Password Credentials**-Flow, der nur für vertrauenswürdige Service-to-Service-Szenarien gedacht ist.
- Die Steigungsdetektion im `CoffeeDetectionService` ist bewusst einfach gehalten und nutzt ein festes Fenster in Sekunden.
- Der `AuthController` (falls aktiviert) gibt Access-Tokens direkt aus und sollte daher nur in Entwicklungsumgebungen verwendet werden.


