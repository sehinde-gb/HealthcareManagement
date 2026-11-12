using System;

namespace HealthcareManagement.Api;

public class PatientService : IPatientService
{
   private readonly IPatientRepository _patientRepository;

    public PatientService(IPatientRepository patientRepository)
    {
        _patientRepository = patientRepository;
    }


    public Patient? FindPatient(string nhsNumber)
    {
        return _patientRepository.FindPatient(nhsNumber);
    }

    public void RegisterPatient(Patient patient)
    {
        // Ask the repository to add the patient to the
        // Entity Framework Core change tracker.
        _patientRepository.AddPatient(patient);

        // Persist the new patient to the database.
        // The application service owns the SaveChanges decision.
        _patientRepository.SaveChanges();
    }

    public void ChangePatientName(string nhsNumber, string newFirstName, string newLastName)
    {
        Patient? patient = _patientRepository.FindPatient(nhsNumber);

        if (patient == null)
        {
            // A missing patient is a resource-not-found condition,
            // rather than an invalid argument.
            throw new PatientNotFoundException("Patient not found");
        }

        patient.ChangeName(newFirstName, newLastName);

        _patientRepository.SaveChanges();

    }


    public void DeletePatient(string nhsNumber)
    {
        Patient? patient =
            _patientRepository.FindPatient(nhsNumber);

        if (patient == null)
        {
            // A missing patient is a resource-not-found condition.
            // Use the same exception type as ChangePatientName().
            throw new PatientNotFoundException("Patient not found");
        }

        _patientRepository.RemovePatient(patient);

        _patientRepository.SaveChanges();
    }

    public IReadOnlyList<Patient> FindPatientsByLastName(string lastName)
    {
        return _patientRepository.FindPatientsByLastName(lastName);
    }

}
