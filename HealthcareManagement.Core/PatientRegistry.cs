public class PatientRegistry : IPatientRepository
{
    private readonly List<Patient> _patients = new();
    public IReadOnlyList<Patient> Patients => _patients;


    public void AddPatient(Patient patient)
    {
        if (_patients.Any(
            p => p.NHSNumber == patient.NHSNumber))
        {
            throw new DuplicatePatientException("NHS Number already exists");
        }

        _patients.Add(patient);
    }


    public Patient? FindPatient(string nhsNumber)
    {
        return _patients.FirstOrDefault(p => p.NHSNumber == nhsNumber);
    }


    public IReadOnlyList<Patient> FindPatientsByLastName(string lastName)
    {
        return _patients.Where(
            p => p.LastName == lastName).ToList();
    }

    public void RemovePatient(string nhsNumber)
    {
        Patient? patient = _patients.FirstOrDefault(p => p.NHSNumber == nhsNumber);

        if (patient == null)
        {
            throw new ArgumentException("Patient not found");
        }

        _patients.Remove(patient);
    }


    public void SaveChanges()
    {
       
    }

    public void RemovePatient(Patient patient)
    {
        _patients.Remove(patient);
    }
}