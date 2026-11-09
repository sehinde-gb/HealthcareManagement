

using System.ComponentModel.DataAnnotations;

namespace HealthcareManagement.Api.Configuration;

// Represents application configuration settings
// that control appointment-related behaviour.
//
// This is a configuration class, not a domain entity.
// Its values can come from appsettings.json,
// environment variables, or other configuration providers.
public class AppointmentSettings
{
    // The default duration of an appointment, in minutes.
    //
    // Range validates that the configured value is
    // between 5 and 240, inclusive.
    //
    // A value outside this range is considered invalid.
    [Range(5, 240)]
    public int DefaultDurationMinutes { get; set; }

    // The maximum number of appointments allowed per day.
    //
    // Range validates that the configured value is
    // between 1 and 100, inclusive.
    //
    // A value outside this range is considered invalid.
    [Range(1, 100)]
    public int MaximumDailyAppointments { get; set; }
}

