
using System;

namespace HealthcareManagement.Data;

public class PatientRepository : IPatientRepository
{
    private readonly HealthcareDbContext _healthcareDbContext;

    // Constructor
    public PatientRepository(HealthcareDbContext healthcareDbContext)
    {
        _healthcareDbContext = healthcareDbContext;
    }

    public void AddPatient(Patient patient)
    {
        // Check whether a patient with this NHS number already exists.
        if (_healthcareDbContext.Patients.Any(
            p => p.NHSNumber == patient.NHSNumber))
        {
            throw new DuplicatePatientException(
                "NHS Number already exists");
        }

        // Stage the new patient in the EF Core change tracker.
        // Do not save here: the application service owns SaveChanges().
        _healthcareDbContext.Patients.Add(patient);
    }

    public Patient? FindPatient(string nhsNumber)
    {
        return _healthcareDbContext.Patients.FirstOrDefault(
            p => p.NHSNumber == nhsNumber);
    }

    public IReadOnlyList<Patient> FindPatientsByLastName(string lastName)
    {
        string normalisedName = lastName.Trim().ToLower();

        return _healthcareDbContext.Patients.Where(
            p => p.LastName.ToLower() == normalisedName).ToList();
    }

    public void SaveChanges()
    {
        _healthcareDbContext.SaveChanges();
    }

    public void RemovePatient(Patient patient)
    {
        // Mark the patient for deletion in the EF Core change tracker.
        _healthcareDbContext.Patients.Remove(patient);

        // Do not save here.
        // PatientService owns the decision to persist the deletion.
    }
}
