
namespace HealthcareManagement.Tests;



public class FakePatientRepository : IPatientRepository
{
    public bool SaveChangesCalled { get; private set; }

    public bool RemovePatientCalled { get; private set; }

    public bool AddPatientCalled { get; private set; }

    public Patient? AddedPatient { get; private set; }

    public Patient? PatientToReturn { get; set; }

    public void AddPatient(Patient patient)
    {
        AddPatientCalled = true;
        AddedPatient = patient;
        
    }

    public Patient? FindPatient(string nhsNumber)
    {
       return PatientToReturn;
    }

    public void SaveChanges()
    {
        SaveChangesCalled = true;
    }


    public void RemovePatient(Patient patient)
    {
        RemovePatientCalled = true;
    }

}
