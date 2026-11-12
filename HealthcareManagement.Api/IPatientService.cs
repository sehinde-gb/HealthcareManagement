using System;

namespace HealthcareManagement.Api;

public interface IPatientService
{
    Patient? FindPatient(string nhsNumber);

    IReadOnlyList<Patient> FindPatientsByLastName(string lastName);

    void RegisterPatient(Patient patient);

    void ChangePatientName(string nhsNumber, string newFirstName, string newLastName);

    void DeletePatient(string nhsNumber);
}
