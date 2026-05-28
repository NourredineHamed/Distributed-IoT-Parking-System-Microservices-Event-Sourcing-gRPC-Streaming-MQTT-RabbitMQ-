using ServicePlaces.Services;

var builder = WebApplication.CreateBuilder(args);

// ✅ AlerteRabbitMqService enregistré en premier (PlaceRepository en dépend)
builder.Services.AddSingleton<AlerteRabbitMqService>();
builder.Services.AddSingleton<IPlaceRepository, PlaceRepository>();
builder.Services.AddHostedService<MqttBackgroundService>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ✅ Ces lignes supprimées — plus nécessaires car injection via constructeur
// var repo = app.Services.GetRequiredService<IPlaceRepository>() as PlaceRepository;
// var alertes = app.Services.GetRequiredService<AlerteRabbitMqService>();
// if (repo is not null) repo.AlerteService = alertes;

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();