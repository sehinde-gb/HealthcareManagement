/**
 * Represents a patient returned by the
 * HealthcareManagement ASP.NET Core API.
 *
 * This interface mirrors the backend's
 * PatientResponse DTO.
 *
 * C# string properties become TypeScript strings.
 * Property names use the expected JSON camelCase format.
 */

export interface PatientResponse {

    // The patient's NHS identifier.
    nhsNumber: string;

    // The patient's first name.
    firstName: string;

    // The patient's surname.
    lastName: string;
}