using ParcVehiculesAPI.Models;
using ParcVehiculesAPI.Services;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Enregistrer le service VehicleApiService
builder.Services.AddScoped<VehicleApiService>();

// Configuration CORS pour permettre les appels depuis d'autres origines
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();
var apiKey = builder.Configuration["ApiSecurity:ApiKey"] ?? string.Empty;

// Configure the HTTP request pipeline.
// On active Swagger même hors Development pour que l'UI FleetManager puisse y accéder.
app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.UseCors("AllowAll");

// Sécurité simple par clé API sur tous les endpoints métier
app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? string.Empty;
    if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }

    if (string.IsNullOrWhiteSpace(apiKey))
    {
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { message = "ApiSecurity:ApiKey n'est pas configurée." });
        return;
    }

    if (!context.Request.Headers.TryGetValue("X-API-Key", out var requestApiKey) ||
        !string.Equals(requestApiKey, apiKey, StringComparison.Ordinal))
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await context.Response.WriteAsJsonAsync(new { message = "Clé API invalide ou absente." });
        return;
    }

    await next();
});

// Endpoint: GET /vehicules - Récupère les véhicules avec pagination et filtres
app.MapGet("/vehicules", async (
    int? page,
    int? pageSize,
    string? immat,
    string? brand,
    string? model,
    VehicleApiService vehicleService) =>
{
    try
    {
        var currentPage = page.GetValueOrDefault(1);
        var currentPageSize = pageSize.GetValueOrDefault(20);
        if (currentPage < 1 || currentPageSize < 1 || currentPageSize > 200)
        {
            return Results.BadRequest(new { message = "Paramètres page/pageSize invalides." });
        }

        var vehicles = await vehicleService.GetVehiclesAsync(currentPage, currentPageSize, immat, brand, model);
        return Results.Ok(vehicles);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erreur lors de la récupération des véhicules: {ex}");
    }
})
.WithName("GetVehicules")
.WithOpenApi()
.Produces<PagedResult<VehicleDto>>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status500InternalServerError);

// Endpoint: GET /vehicules/{immat} - Récupère un véhicule par son immatriculation
app.MapGet("/vehicules/{immat}", async (string immat, VehicleApiService vehicleService) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(immat))
        {
            return Results.BadRequest("L'immatriculation est requise.");
        }

        var vehicle = await vehicleService.GetVehicleByImmatAsync(immat);
        
        if (vehicle == null)
        {
            return Results.NotFound($"Aucun véhicule trouvé avec l'immatriculation '{immat}'.");
        }

        return Results.Ok(vehicle);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erreur lors de la récupération du véhicule: {ex.Message}");
    }
})
.WithName("GetVehiculeByImmat")
.WithOpenApi()
.Produces<VehicleDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status500InternalServerError);

// Endpoint: POST /vehicules - Crée un nouveau véhicule
app.MapPost("/vehicules", async (CreateVehicleDto vehicle, VehicleApiService vehicleService) =>
{
    try
    {
        if (vehicle == null)
        {
            return Results.BadRequest("Les données du véhicule sont requises.");
        }

        var validation = VehicleApiService.ValidateVehicleData(
            vehicle.RegistrationNumber,
            vehicle.Brand,
            vehicle.Model,
            vehicle.Year,
            vehicle.TankCapacity,
            vehicle.AverageFuelConsumption);

        if (!validation.Success)
        {
            return Results.BadRequest(new { message = validation.Message });
        }

        var (success, message, vehicleId) = await vehicleService.CreateVehicleAsync(vehicle);

        if (!success)
        {
            return Results.BadRequest(new { message, vehicleId });
        }

        // Notification locale FleetManager pour les créations via ParcVehiculesAPI.
        await TryAppendFleetManagerNotificationAsync(
            vehicle.RegistrationNumber,
            vehicle.Brand,
            vehicle.Model,
            "ParcVehiculesAPI");

        // Récupérer le véhicule créé pour le retourner
        var createdVehicle = await vehicleService.GetVehicleByImmatAsync(vehicle.RegistrationNumber);
        
        return Results.Created($"/vehicules/{vehicle.RegistrationNumber}", createdVehicle);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erreur lors de la création du véhicule: {ex.Message}");
    }
})
.WithName("CreateVehicule")
.WithOpenApi()
.Produces<VehicleDto>(StatusCodes.Status201Created)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status500InternalServerError);

// Endpoint: PUT /vehicules/{immat} - Met à jour un véhicule
app.MapPut("/vehicules/{immat}", async (string immat, UpdateVehicleDto vehicle, VehicleApiService vehicleService) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(immat))
        {
            return Results.BadRequest(new { message = "L'immatriculation est requise." });
        }

        var validation = VehicleApiService.ValidateVehicleData(
            immat,
            vehicle.Brand,
            vehicle.Model,
            vehicle.Year,
            vehicle.TankCapacity,
            vehicle.AverageFuelConsumption);

        if (!validation.Success)
        {
            return Results.BadRequest(new { message = validation.Message });
        }

        var (success, message) = await vehicleService.UpdateVehicleAsync(immat, vehicle);
        if (!success)
        {
            return Results.NotFound(new { message });
        }

        var updated = await vehicleService.GetVehicleByImmatAsync(immat);
        return Results.Ok(updated);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erreur lors de la mise à jour du véhicule: {ex.Message}");
    }
})
.WithName("UpdateVehicule")
.WithOpenApi()
.Produces<VehicleDto>(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status500InternalServerError);

// Endpoint: DELETE /vehicules/{immat} - Supprime un véhicule
app.MapDelete("/vehicules/{immat}", async (string immat, VehicleApiService vehicleService) =>
{
    try
    {
        if (string.IsNullOrWhiteSpace(immat))
        {
            return Results.BadRequest(new { message = "L'immatriculation est requise." });
        }

        var (success, message) = await vehicleService.DeleteVehicleAsync(immat);
        return success
            ? Results.Ok(new { message })
            : Results.NotFound(new { message });
    }
    catch (Exception ex)
    {
        return Results.Problem($"Erreur lors de la suppression du véhicule: {ex.Message}");
    }
})
.WithName("DeleteVehicule")
.WithOpenApi()
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status400BadRequest)
.Produces(StatusCodes.Status404NotFound)
.Produces(StatusCodes.Status500InternalServerError);

app.Run();

static async Task TryAppendFleetManagerNotificationAsync(string registrationNumber, string brand, string model, string source)
{
    try
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrWhiteSpace(appData))
        {
            return;
        }

        var folder = Path.Combine(appData, "FleetManager");
        Directory.CreateDirectory(folder);
        var filePath = Path.Combine(folder, "app_notifications.json");

        List<FleetManagerAppNotification> notifications;
        if (File.Exists(filePath))
        {
            var existingJson = await File.ReadAllTextAsync(filePath);
            notifications = JsonSerializer.Deserialize<List<FleetManagerAppNotification>>(existingJson) ?? new List<FleetManagerAppNotification>();
        }
        else
        {
            notifications = new List<FleetManagerAppNotification>();
        }

        var now = DateTime.Now;
        notifications.Add(new FleetManagerAppNotification
        {
            Id = $"App_VehicleCreatedApi_{registrationNumber}_{now:yyyyMMddHHmmssfff}",
            Type = 5, // AlertType.VehicleInactive côté FleetManager
            Title = "Véhicule ajouté (API)",
            Message = $"{registrationNumber} - {brand} {model} ajouté via {source}.",
            VehicleRegistration = registrationNumber,
            Date = now,
            Priority = 2, // AlertPriority.Medium côté FleetManager
            IsRead = false
        });

        const int maxItems = 300;
        notifications = notifications
            .OrderByDescending(n => n.Date)
            .Take(maxItems)
            .ToList();

        var outputJson = JsonSerializer.Serialize(notifications, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(filePath, outputJson);
    }
    catch
    {
        // Ne jamais bloquer la création API si la notification échoue.
    }
}

internal sealed class FleetManagerAppNotification
{
    public string Id { get; set; } = string.Empty;
    public int Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? VehicleRegistration { get; set; }
    public DateTime Date { get; set; }
    public int Priority { get; set; }
    public bool IsRead { get; set; }
}
