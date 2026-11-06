
namespace HealthcareManagement.Api;

// Represents an application-level failure where a requested
// patient cannot be found.
//
// A central exception handler can use this exception type
// to return HTTP 404 Not Found.
public class PatientNotFoundException : Exception
{
    // Pass the supplied message to the base Exception class.
    public PatientNotFoundException(string message)
        : base(message)
    {
    }
}

