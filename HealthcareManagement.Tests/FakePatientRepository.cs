
using SQLitePCL;

namespace HealthcareManagement.Tests;

/*
    FAKE PATIENT REPOSITORY
    =======================

    This class is a TEST DOUBLE used by the PatientService unit tests.

    Production application:

        PatientService
             ↓
        IPatientRepository
             ↓
        PatientRepository
             ↓
        HealthcareDbContext
             ↓
        EF Core / SQLite

    Unit test:

        PatientService
             ↓
        IPatientRepository
             ↓
        FakePatientRepository

    FakePatientRepository implements the SAME IPatientRepository contract
    as the real PatientRepository.

    This means PatientService can use the fake without needing to know
    whether it received the real repository or the test repository.

    The fake does NOT use:
        - HealthcareDbContext
        - EF Core
        - SQLite

    Instead, it lets the tests:

        1. CONTROL what the repository returns.
        2. RECORD what PatientService asks the repository to do.

    This keeps PatientService unit tests focused on PatientService itself.
*/

public class FakePatientRepository : IPatientRepository
{
    /*
        INTERACTION RECORDING FLAGS

        These properties allow a test to ask:

            "Did PatientService call this repository method?"

        They start as false.

        The corresponding fake method changes them to true when called.
    */

    public bool SaveChangesCalled { get; private set; }

    public bool RemovePatientCalled { get; private set; }

    public bool AddPatientCalled { get; private set; }


    /*
        RECORD THE PATIENT PASSED TO AddPatient()

        AddPatientCalled tells us WHETHER AddPatient() was called.

        AddedPatient tells us WHICH Patient object was passed to it.

        This lets a test verify both:

            interaction → AddPatient() was called

            data        → the expected Patient was supplied
    */
    public Patient? AddedPatient { get; private set; }


    /*
        CONTROL WHAT FindPatient() RETURNS

        The unit test sets this property during ARRANGE.

        Example:

            fakeRepository.PatientToReturn = patient;

        means:

            FindPatient(...) → return that Patient

        Whereas:

            fakeRepository.PatientToReturn = null;

        means:

            FindPatient(...) → simulate "patient not found"

        This allows the unit test to create different scenarios without
        using a real database.
    */
    public Patient? PatientToReturn { get; set; }

    public List<Patient> _patients { get; set; } = [];




    public void AddPatient(Patient patient)
    {
        /*
            Record that PatientService called AddPatient().
        */
        AddPatientCalled = true;

        /*
            Remember WHICH Patient was passed in so that the test
            can inspect it later.
        */
        AddedPatient = patient;
    }


    public void AddPatientToCollection(Patient patient)
    {
        _patients.Add(patient);
    }


    public Patient? FindPatient(string nhsNumber)
    {
        /*
            A real PatientRepository would search the database.

            This fake simply returns whatever the test placed in
            PatientToReturn during ARRANGE.
        */
        return PatientToReturn;
    }

    public IReadOnlyList<Patient> FindPatientsByLastName(string lastName)
    {
        string normalisedName = lastName.Trim();

        return _patients.Where(p => string.Equals(p.LastName, normalisedName, StringComparison.OrdinalIgnoreCase))
        .ToList();
    }

    public void SaveChanges()
    {
        /*
            A real repository would persist changes through EF Core.

            The fake does not persist anything.

            It only records that PatientService requested a save.
        */
        SaveChangesCalled = true;
    }


    public void RemovePatient(Patient patient)
    {
        /*
            A real repository would tell EF Core to remove the Patient.

            The fake only records that PatientService requested
            the removal.
        */
        RemovePatientCalled = true;
    }
}