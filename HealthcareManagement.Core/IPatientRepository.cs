

public interface IPatientRepository
{
    void AddPatient(Patient patient);
    Patient? FindPatient(string nhsNumber);
    
    void SaveChanges();

    void RemovePatient(Patient patient);
}
