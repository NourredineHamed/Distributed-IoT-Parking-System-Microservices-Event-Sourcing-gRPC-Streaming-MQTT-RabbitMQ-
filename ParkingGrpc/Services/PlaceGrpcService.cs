using Grpc.Core;
using ParkingGrpc.Protos;
using ParkingConsole.Models;

// Alias pour éviter le conflit de noms
using IPlaceServiceMetier = ParkingConsole.Services.IPlaceService;

namespace ParkingGrpc.Services;

public class PlaceGrpcService : ParkingGrpc.Protos.PlaceService.PlaceServiceBase
{
    private readonly IPlaceServiceMetier _placeService;
    private readonly ILogger<PlaceGrpcService> _logger;
    private readonly PlaceEventService _eventService;

    public PlaceGrpcService(
        IPlaceServiceMetier placeService,
        ILogger<PlaceGrpcService> logger,
        PlaceEventService eventService)
    {
        _placeService = placeService;
        _logger = logger;
        _eventService = eventService;
    }

    // ── GetAllPlaces ────────────────────────────────────────────
    public override Task<PlaceList> GetAllPlaces(Empty request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetAllPlaces");
        var places = _placeService.Obtenir();
        var response = new PlaceList();
        foreach (var place in places)
            response.Places.Add(MapToProto(place));
        return Task.FromResult(response);
    }

    // ── GetPlace ────────────────────────────────────────────────
    public override Task<PlaceResponse> GetPlace(PlaceRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC GetPlace - ID: {Id}", request.Id);
        var place = _placeService.Obtenir(request.Id);
        if (place == null)
            return Task.FromResult(new PlaceResponse
            {
                Success = false,
                Message = $"La place avec l'ID {request.Id} n'existe pas."
            });
        return Task.FromResult(new PlaceResponse
        {
            Place = MapToProto(place),
            Success = true,
            Message = "Place récupérée avec succès"
        });
    }

    // ── GetPlacesByEtage ────────────────────────────────────────
    public override Task<PlaceList> GetPlacesByEtage(EtageRequest request, ServerCallContext context)
    {
        var places = _placeService.ObtenirParEtage(request.Etage);
        var response = new PlaceList();
        foreach (var place in places)
            response.Places.Add(MapToProto(place));
        return Task.FromResult(response);
    }

    // ── GetStats ────────────────────────────────────────────────
    public override Task<PlaceStats> GetStats(Empty request, ServerCallContext context)
    {
        var resume = _placeService.ObteniRresume();
        return Task.FromResult(new PlaceStats
        {
            TotalPlaces = resume.TotalPlaces,
            PlacesLibres = resume.PlacesLibres,
            PlacesOccupees = resume.PlacesOccupees,
            TauxOccupation = resume.TauxOccupation
        });
    }

    // ── UpdatePlace (avec événement) ────────────────────────────
    public override async Task<UpdatePlaceResponse> UpdatePlace(
        UpdatePlaceRequest request, ServerCallContext context)
    {
        _logger.LogInformation("gRPC UpdatePlace - ID: {Id}, EstOccupee: {EstOccupee}",
            request.Id, request.EstOccupee);

        var place = _placeService.Obtenir(request.Id);
        if (place == null)
            return new UpdatePlaceResponse
            {
                Success = false,
                Message = $"La place avec l'ID {request.Id} n'existe pas."
            };

        bool success;
        string eventType;
        if (request.EstOccupee)
        {
            success = _placeService.OccuperPlace(request.Id);
            eventType = "OCCUPIED";
        }
        else
        {
            success = _placeService.LibererPlace(request.Id);
            eventType = "FREED";
        }

        if (!success)
            return new UpdatePlaceResponse
            {
                Success = false,
                Message = "Impossible de mettre à jour la place."
            };

        place = _placeService.Obtenir(request.Id);

        // Publier l'événement pour les subscribers
        await _eventService.PublishAsync(new PlaceUpdate
        {
            Place = MapToProto(place!),
            EventType = eventType,
            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        });

        return new UpdatePlaceResponse
        {
            Place = MapToProto(place!),
            Success = true,
            Message = "Place mise à jour avec succès"
        };
    }

    // ── WatchPlaces (Server Streaming) ─────────────────────────
    public override async Task WatchPlaces(
        Empty request,
        IServerStreamWriter<PlaceUpdate> responseStream,
        ServerCallContext context)
    {
        string subscriberId = Guid.NewGuid().ToString();
        _logger.LogInformation("Client connecté WatchPlaces : {SubscriberId}", subscriberId);

        var channel = _eventService.Subscribe(subscriberId);
        try
        {
            await foreach (var update in channel.Reader.ReadAllAsync(context.CancellationToken))
            {
                if (context.CancellationToken.IsCancellationRequested)
                    break;

                _logger.LogDebug("Envoi événement à {SubscriberId} : {EventType}",
                    subscriberId, update.EventType);

                try
                {
                    await responseStream.WriteAsync(update);
                }
                catch
                {
                    break; // client disconnected
                }
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Client déconnecté : {SubscriberId}", subscriberId);
        }
        finally
        {
            _eventService.Unsubscribe(subscriberId);
        }
    }

    // ── UploadSensorData (Client Streaming) ────────────────────
    public override async Task<UploadSummary> UploadSensorData(
        IAsyncStreamReader<SensorData> requestStream,
        ServerCallContext context)
    {
        _logger.LogInformation("Début réception flux de données capteurs");
        var startTime = DateTime.UtcNow;
        int totalMessages = 0;
        var placesUpdated = new HashSet<int>();

        try
        {
            await foreach (var data in requestStream.ReadAllAsync(context.CancellationToken))
            {
                totalMessages++;
                _logger.LogDebug("Donnée capteur - Sensor: {SensorId}, Place: {PlaceId}, Value: {Value}",
                    data.SensorId, data.PlaceId, data.Value);

                bool shouldBeOccupied = data.Value >= 0.5;
                var place = _placeService.Obtenir(data.PlaceId);

                if (place != null && place.EstOccupee != shouldBeOccupied)
                {
                    bool success = shouldBeOccupied
                        ? _placeService.OccuperPlace(data.PlaceId)
                        : _placeService.LibererPlace(data.PlaceId);

                    if (success)
                    {
                        placesUpdated.Add(data.PlaceId);
                        place = _placeService.Obtenir(data.PlaceId);
                        await _eventService.PublishAsync(new PlaceUpdate
                        {
                            Place = MapToProto(place!),
                            EventType = shouldBeOccupied ? "OCCUPIED" : "FREED",
                            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                        });
                    }
                }
            }

            _logger.LogInformation("Fin flux - {TotalMessages} messages, {PlacesUpdated} places",
                totalMessages, placesUpdated.Count);

            return new UploadSummary
            {
                TotalMessages = totalMessages,
                PlacesUpdated = placesUpdated.Count,
                StartTime = startTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                EndTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Success = true,
                Message = $"{totalMessages} messages traités avec succès"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erreur lors du traitement du flux de capteurs");
            return new UploadSummary
            {
                TotalMessages = totalMessages,
                PlacesUpdated = placesUpdated.Count,
                Success = false,
                Message = $"Erreur : {ex.Message}"
            };
        }
    }

    // ── ControlPlaces (Bidirectionnel) ──────────────────────────
    public override async Task ControlPlaces(
        IAsyncStreamReader<ControlMessage> requestStream,
        IServerStreamWriter<ControlResponse> responseStream,
        ServerCallContext context)
    {
        string clientId = Guid.NewGuid().ToString();
        _logger.LogInformation("Client connecté ControlPlaces : {ClientId}", clientId);

        try
        {
            await foreach (var message in requestStream.ReadAllAsync(context.CancellationToken))
            {
                _logger.LogDebug("Commande de {ClientId} : {Command} place {PlaceId}",
                    clientId, message.Command, message.PlaceId);

                ControlResponse response = message.Command switch
                {
                    "GET_STATUS" => await HandleGetStatus(message.PlaceId),
                    "OCCUPY" => await HandleOccupy(message.PlaceId),
                    "FREE" => await HandleFree(message.PlaceId),
                    "PING" => new ControlResponse
                    {
                        Status = "OK",
                        Message = "PONG",
                        Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                    },
                    _ => new ControlResponse
                    {
                        Status = "ERROR",
                        Message = $"Commande inconnue : {message.Command}",
                        Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                    }
                };

                await responseStream.WriteAsync(response);
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Client déconnecté : {ClientId}", clientId);
        }
    }

    // ── Handlers bidirectionnel ─────────────────────────────────
    private async Task<ControlResponse> HandleGetStatus(int placeId)
    {
        var place = _placeService.Obtenir(placeId);
        if (place == null)
            return new ControlResponse
            {
                Status = "ERROR",
                Message = $"Place {placeId} non trouvée",
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            };
        return new ControlResponse
        {
            Status = "OK",
            Message = $"Place {place.Numero} est {(place.EstOccupee ? "occupée" : "libre")}",
            Place = MapToProto(place),
            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        };
    }

    private async Task<ControlResponse> HandleOccupy(int placeId)
    {
        var place = _placeService.Obtenir(placeId);
        if (place == null)
            return new ControlResponse { Status = "ERROR", Message = $"Place {placeId} non trouvée", Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") };

        bool success = _placeService.OccuperPlace(placeId);
        if (success)
        {
            place = _placeService.Obtenir(placeId);
            await _eventService.PublishAsync(new PlaceUpdate
            {
                Place = MapToProto(place!),
                EventType = "OCCUPIED",
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            });
        }
        return new ControlResponse
        {
            Status = success ? "OK" : "ERROR",
            Message = success ? "Place occupée avec succès" : "Impossible d'occuper la place",
            Place = success ? MapToProto(_placeService.Obtenir(placeId)!) : null,
            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        };
    }

    private async Task<ControlResponse> HandleFree(int placeId)
    {
        var place = _placeService.Obtenir(placeId);
        if (place == null)
            return new ControlResponse { Status = "ERROR", Message = $"Place {placeId} non trouvée", Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ") };

        bool success = _placeService.LibererPlace(placeId);
        if (success)
        {
            place = _placeService.Obtenir(placeId);
            await _eventService.PublishAsync(new PlaceUpdate
            {
                Place = MapToProto(place!),
                EventType = "FREED",
                Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
            });
        }
        return new ControlResponse
        {
            Status = success ? "OK" : "ERROR",
            Message = success ? "Place libérée avec succès" : "Impossible de libérer la place",
            Place = success ? MapToProto(_placeService.Obtenir(placeId)!) : null,
            Timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
        };
    }

    // ── MapToProto ──────────────────────────────────────────────
    private PlaceMessage MapToProto(Place place) => new PlaceMessage
    {
        Id = place.Id,
        Numero = place.Numero,
        Etage = place.Etage,
        EstOccupee = place.EstOccupee,
        DateDerniereMiseAJour = place.DateDerniereMiseAJour.ToString("yyyy-MM-ddTHH:mm:ss"),
        Description = place.Description
    };
}