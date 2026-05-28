# Smart Parking IoT System (Microservices Architecture)

Production-style integrated IoT platform built with `.NET 8` to simulate a smart parking infrastructure using distributed services, asynchronous messaging, and secure API management.

## Overview

This project is the final integrated system of 14 practical lab exercises (TP), consolidated into one coherent microservices architecture.

It simulates a real-world smart parking environment where IoT sensors continuously publish occupancy and air-quality data, services react in near real-time, and operators access secured APIs through a gateway.

The platform combines synchronous APIs, streaming communication, and event-driven messaging to model enterprise-grade backend design for smart city scenarios.

## Architecture

The system follows a distributed event-driven architecture with clear service boundaries:

- Sensors publish telemetry through MQTT topics.
- Domain services consume telemetry and update parking state.
- Business events are propagated through RabbitMQ for decoupled processing.
- Notification and history services consume events independently.
- gRPC streaming provides live updates to connected clients.
- API Gateway centralizes authentication, routing, and traffic governance.

### Data Flow

```text
CapteurSimule (IoT Sensors)
        |
        v
   MQTT Broker (Mosquitto + TLS)
        |
        v
ServicePlaces / ServiceQualiteAir
        |
        v
  RabbitMQ (Fanout Exchange)
     |                 |
     v                 v
ServiceNotifications   ServiceHistorique (Event Store)
        ^
        |
   API Gateway (JWT + Rate Limiting)
        |
        v
Client Console / REST Consumers / gRPC Consumers
```

### Mermaid Diagram (Source-Code Aligned)

```mermaid
flowchart LR
  subgraph IoT["IoT Layer"]
    CS["CapteurSimule"]
    MQTT["Mosquitto MQTT Broker<br/>localhost:8883 (TLS)"]
    CS -- "parking/places/{id}/etat" --> MQTT
    CS -- "parking/qualite/co2" --> MQTT
  end

  subgraph Core["Core Services (.NET)"]
    SP["ServicePlaces"]
    SQ["ServiceQualite"]
    RMQ["RabbitMQ<br/>Exchange: parking.alertes (fanout)"]
    SN["ServiceNotifications<br/>Queue: notifications.parking"]
    SH["ServiceHistorique<br/>Queue: historique.parking"]

    MQTT --> SP
    MQTT --> SQ
    SP -- "OCCUPATION_CRITIQUE event" --> RMQ
    RMQ --> SN
    RMQ --> SH
  end

  subgraph Access["Access & Clients"]
    GW["API Gateway<br/>JWT + Rate Limiting"]
    CLI["ClientConsole / REST Clients"]
    CLI --> GW
    GW --> SP
    GW --> SQ
    GW --> SN
    GW --> SH
  end

  subgraph Grpc["Real-Time gRPC Module (Bonus)"]
    PG["ParkingGrpc :50051"]
    GC["ParkingGrpcClient"]
    GC <-->|"WatchPlaces / UploadSensorData / ControlPlaces"| PG
  end
```



## Tech Stack

- `.NET 8`
- `ASP.NET Core Web API`
- `gRPC` (Unary, Server Streaming, Bidirectional Streaming)
- `MQTT` with `Mosquitto`
- `RabbitMQ` (fanout, event-driven messaging)
- `JWT Authentication` (API Gateway)
- `TLS` for MQTT transport security
- `Docker` (optional for broker infrastructure)

## Microservices

- `ServicePlaces`  
Core parking domain service. Consumes sensor occupancy data via MQTT, maintains place status, and emits threshold/occupancy events.
- `ServiceHistorique`  
Event sourcing service that stores domain events and reconstructs parking history/timeline.
- `ServiceNotifications`  
Subscribes to RabbitMQ events and generates operational alerts when occupancy thresholds are exceeded.
- `ServiceQualiteAir` (`ServiceQualite`)  
Ingests air-quality telemetry (e.g., CO2) from MQTT and exposes environmental indicators.
- `ApiGateway`  
Single secured entry point for clients. Handles JWT authentication, route forwarding, and request rate limiting.
- `CapteurSimule`  
IoT simulator that generates realistic sensor streams for parking occupancy and environmental data.

## Key Features

- Real-time parking status updates
- 80% occupancy alerting mechanism
- Event sourcing for historical reconstruction and auditability
- gRPC streaming for low-latency live data consumption
- MQTT-based IoT sensor ingestion
- RabbitMQ event-driven inter-service communication
- JWT-secured API Gateway with centralized access control

## How It Works (End-to-End Flow)

1. `CapteurSimule` publishes parking and air-quality telemetry to MQTT topics.
2. `ServicePlaces` and `ServiceQualite` consume and process incoming sensor messages.
3. `ServicePlaces` emits occupancy-related domain events to RabbitMQ.
4. `ServiceNotifications` listens to events and triggers alerts when occupancy exceeds 80%.
5. `ServiceHistorique` persists all relevant events for replay and timeline reconstruction.
6. `ApiGateway` exposes secured endpoints and routes requests to the proper microservice.
7. Client applications consume both REST endpoints and gRPC streams for real-time monitoring.

## How to Run

### Prerequisites

- .NET 8 SDK installed
- Mosquitto broker available on `localhost:8883`
- RabbitMQ available on `localhost:5672`

Optional infrastructure with Docker:

```bash
docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
docker run -d --name mosquitto -p 8883:8883 eclipse-mosquitto
```

### Startup Sequence

1. Start Mosquitto (MQTT broker with TLS configuration).
2. Start RabbitMQ.
3. Run core microservices:
  - `ServicePlaces`
  - `ServiceQualite`
  - `ServiceHistorique`
  - `ServiceNotifications`
4. Run `ApiGateway`.
5. Run `CapteurSimule` to inject live IoT data.
6. Run `ClientConsole` (optional) to validate end-to-end behavior.

Typical command pattern:

```powershell
cd <ServiceFolder>
dotnet run
```

## Bonus Features

- **gRPC Streaming (`WatchPlaces`)** for continuous real-time occupancy updates
- **Event Sourcing in `ServiceHistorique`** for deterministic replay and state reconstruction





