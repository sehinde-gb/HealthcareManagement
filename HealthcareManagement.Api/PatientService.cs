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
        _patientRepository.AddPatient(patient);
    }

    public void ChangePatientName(string nhsNumber, string newFirstName, string newLastName)
    {
        Patient? patient = _patientRepository.FindPatient(nhsNumber);

        if (patient == null)
        {
            throw new ArgumentException("Patient not found");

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
            throw new ArgumentException("Patient not found");
        }

        _patientRepository.RemovePatient(patient);

        _patientRepository.SaveChanges();
    }


    
}
