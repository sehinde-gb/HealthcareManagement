

public interface IPatientRepository
{
    void AddPatient(Patient patient);
    Patient? FindPatient(string nhsNumber);

    IReadOnlyList<Patient> FindPatientsByLastName(string lastName);
    
    void SaveChanges();

    void RemovePatient(Patient patient);
}
