using HealthcareManagement.Api;
using System.ComponentModel.DataAnnotations;
using HealthcareManagement.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);


// Register service and repository implementations with dependency injection
builder.Services.AddScoped<IPatientService, PatientService>();
builder.Services.AddScoped<IPatientRepository, PatientRepository>();

builder.Services.AddDbContext<HealthcareDbContext>(options =>
    options.UseSqlite("Data Source=healthcare.db"));

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();




var app = builder.Build();


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();







// Patient Registry is injected here
app.MapGet("/patients/{nhsNumber}", (string nhsNumber, IPatientService patientService) =>
{
    Patient? foundPatient =
        patientService.FindPatient(nhsNumber);

    if (foundPatient == null)
    {
        return Results.NotFound();
    }

    return Results.Ok(foundPatient);
});


app.MapPost("/patients", (RegisterPatientRequest request, IPatientService patientService) =>
{
    try
    {
        var validationResults = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
        request, // WHAT to validate
        new ValidationContext(request), // CONTEXT for validation
        validationResults, // WHERE to put errors.
        true); //VALIDATE properties too

        if (!isValid)
        {
            return Results.BadRequest(validationResults);
        }

        Patient patient = new Patient(
            request.NHSNumber,
            request.FirstName,
            request.LastName);

        patientService.RegisterPatient(patient);

        return Results.Created(
            $"/patients/{patient.NHSNumber}",
            patient);
    }
    catch (DuplicatePatientException ex)
    {
        return Results.Conflict(ex.Message);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(ex.Message);
    }
});


app.MapPut("/patients/{nhsNumber}/name", (
    string nhsNumber,
    ChangePatientNameRequest request,
    IPatientService patientService) =>
    {
        try
            {
                var validationResults = new List<ValidationResult>();

                bool isValid = Validator.TryValidateObject(request,
                            new ValidationContext(request),
                            validationResults, true);

                if (!isValid)
                {
                    return Results.BadRequest(validationResults);
                }

                patientService.ChangePatientName(nhsNumber, request.FirstName, request.LastName);
                return Results.NoContent();
            }
            catch (ArgumentException ex)
            {
                return Results.BadRequest(ex.Message);
            }
    });


    app.MapDelete("/patients/{nhsNumber}", (string nhsNumber, 
        IPatientService patientService) =>
        {
        try
        {
            patientService.DeletePatient(nhsNumber);

            return Results.NoContent();
        }
        catch (ArgumentException ex)
        {
            return Results.NotFound(ex.Message);
        }
    });
app.Run();

public partial class Program
{
}
