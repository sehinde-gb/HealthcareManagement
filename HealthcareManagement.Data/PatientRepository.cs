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
    if (_healthcareDbContext.Patients.Any(
        p => p.NHSNumber == patient.NHSNumber))
    {
        throw new DuplicatePatientException("NHS Number already exists");
    }

    _healthcareDbContext.Patients.Add(patient);
    _healthcareDbContext.SaveChanges();
}
    public Patient? FindPatient(string nhsNumber)
    {
        return _healthcareDbContext.Patients.FirstOrDefault(
            p => p.NHSNumber == nhsNumber);
    }


    public void SaveChanges()
    {
        _healthcareDbContext.SaveChanges();
    }

    public void RemovePatient(Patient patient)
    {
         _healthcareDbContext.Patients.Remove(patient);
         _healthcareDbContext.SaveChanges();
    }

}
