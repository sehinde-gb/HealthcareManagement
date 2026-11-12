using HealthcareManagement.Api;

namespace HealthcareManagement.Tests.Services;

/*
    PATIENT SERVICE UNIT TESTS
    ==========================

    These are UNIT tests for PatientService.

    The important boundary is:

        PatientService
             ↓
        IPatientRepository
             ↓
        FakePatientRepository

    We deliberately do NOT use:
        - PatientRepository
        - HealthcareDbContext
        - EF Core
        - SQLite
        - HTTP

    Why?

    Because these tests are trying to answer one focused question:

        "Does PatientService behave correctly?"

    FakePatientRepository replaces the real repository so that
    PatientService can be tested in isolation.

    Most tests follow the AAA pattern:

        ARRANGE → What do I need before the test?
        ACT     → What behaviour am I testing?
        ASSERT  → Did the expected result happen?
*/

public class PatientServiceTests
{
    [Fact]

    /*
        Test naming pattern:

        FindPatient _ PatientExists _ ReturnsPatient
             ↑              ↑              ↑
           METHOD        SCENARIO       EXPECTED
    */
    public void FindPatient_PatientExists_ReturnsPatient()
    {
        // ARRANGE
        // Create the Patient that we want the fake repository to return.
        var patient = new Patient(
            "9434765919",
            "Sarah",
            "Jones");

        var fakeRepository = new FakePatientRepository();

        /*
            Configure the fake repository.

            When PatientService later calls FindPatient(),
            FakePatientRepository will return this Patient object.
        */
        fakeRepository.PatientToReturn = patient;

        /*
            PatientService expects an IPatientRepository.

            FakePatientRepository implements that interface, so we can
            inject the fake instead of the real PatientRepository.
        */
        var service = new PatientService(fakeRepository);

        // ACT
        // Call the behaviour that this unit test is testing.
        Patient? result =
            service.FindPatient("9434765919");

        // ASSERT
        // Check the state returned by PatientService.
        Assert.Equal(
            "9434765919",
            result?.NHSNumber);
    }


     [Fact]
    public void FindPatientsByLastName_MultipleMatches_ReturnsMatchingPatients()
    {
        // ARRANGE
        // Create multiple patients
        var patient1 = new Patient(
            "1111111111",
            "John",
            "Smith");

        var patient2 = new Patient(
            "2222222222",
            "Mary",
            "Smith");

        var patient3 = new Patient(
            "3333333333",
            "David",
            "Jones");

        var fakeRepository = new FakePatientRepository();

        // Create the service using the fake repository.
        var service = new PatientService(fakeRepository);


         /*
            Configure the fake repository.

            When PatientService later calls FindPatient(),
            FakePatientRepository will return this Patient object.
        */
        fakeRepository.AddPatientToCollection(patient1);
        fakeRepository.AddPatientToCollection(patient2);
        fakeRepository.AddPatientToCollection(patient3);



        // ACT
       IReadOnlyList<Patient> results = service.FindPatientsByLastName("Smith");


        // ASSERT
        Assert.NotNull(results);
        Assert.Equal(2, results.Count);

        Assert.Contains(results, p => p.NHSNumber == "1111111111");
        Assert.Contains(results, p => p.NHSNumber == "2222222222");

        Assert.DoesNotContain(results, p => p.NHSNumber == "3333333333");


    }


    [Fact]
    public void FindPatient_PatientNotFound_ReturnsNull()
    {
        // ARRANGE
        var fakeRepository = new FakePatientRepository();

        /*
            Configure the fake to simulate:
            "No patient was found."
        */
        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        // ACT
        Patient? result =
            service.FindPatient("9434765919");

        // ASSERT
        Assert.Null(result);
    }


    [Fact]
    public void ChangePatientName_PatientNotFound_ThrowsPatientNotFoundException()
    {
        // ARRANGE
        var fakeRepository = new FakePatientRepository();

        // Simulate the repository being unable to find the patient.
        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        /*
            ACT

            We store the method call inside an Action instead of executing
            it immediately.

            This gives Assert.Throws() control over WHEN the code runs.

            In other words:

                Action act = instructions for later execution

            The lambda:

                () => service.ChangePatientName(...)

            does not run ChangePatientName at this line.
        */
        Action act = () =>
            service.ChangePatientName(
                "9434765919",
                "Sarah",
                "Williams");

        // ASSERT
        // Assert.Throws executes the Action and expects PatientNotFoundException.
        // This distinguishes a missing patient from an invalid argument.
        Assert.Throws<PatientNotFoundException>(act);
    }


    [Fact]
    public void ChangePatientName_PatientExists_ChangesPatientName()
    {
        // ARRANGE
        var patient = new Patient(
            "9434765919",
            "Sarah",
            "Jones");

        var fakeRepository = new FakePatientRepository();

        // Simulate finding Sarah Jones in the repository.
        fakeRepository.PatientToReturn = patient;

        var service = new PatientService(fakeRepository);

        // ACT
        service.ChangePatientName(
            "9434765919",
            "Sarah",
            "Williams");

        /*
            ASSERT — STATE

            Check the state of the Patient object after the service call.

            Expected:
                Jones → Williams
        */
        Assert.Equal(
            "Williams",
            patient.LastName);

        /*
            ASSERT — INTERACTION

            Changing the C# object is not enough for the real application.

            PatientService must also tell the repository to save the change.

            The fake records whether SaveChanges() was called.
        */
        Assert.True(
            fakeRepository.SaveChangesCalled);
    }


    [Fact]
    public void DeletePatient_PatientExists_RemovesPatient()
    {
        // ARRANGE
        var patient = new Patient(
            "9434765919",
            "Sarah",
            "Jones");

        var fakeRepository = new FakePatientRepository();

        fakeRepository.PatientToReturn = patient;

        var service = new PatientService(fakeRepository);

        // ACT
        service.DeletePatient("9434765919");

        /*
            ASSERT — INTERACTIONS

            For a successful delete we expect PatientService to:

                1. tell the repository to remove the Patient
                2. tell the repository to save the change

            These assertions were particularly important because the
            stronger unit test exposed the earlier missing SaveChanges()
            call in the production DeletePatient implementation.
        */
        Assert.True(
            fakeRepository.RemovePatientCalled);

        Assert.True(
            fakeRepository.SaveChangesCalled);
    }


    [Fact]
    public void DeletePatient_PatientNotFound_ThrowsPatientNotFoundException()
    {
        // ARRANGE
        var fakeRepository = new FakePatientRepository();

        // Simulate "patient not found".
        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        /*
            ACT

            Store the operation as an Action so Assert.Throws()
            can execute it and observe the exception.
        */
        Action act = () =>
            service.DeletePatient("9434765919");

        // ASSERT
        // ASSERT
        // Verify that a missing patient produces the specific
        // PatientNotFoundException rather than ArgumentException.
        Assert.Throws<PatientNotFoundException>(act);
    }


    [Fact]
    public void RegisterPatient_AddsPatient()
    {
        // ARRANGE
        var patient = new Patient(
            "9434765919",
            "Sarah",
            "Jones");

        var fakeRepository = new FakePatientRepository();

        var service = new PatientService(fakeRepository);

        // ACT
        service.RegisterPatient(patient);

        /*
            ASSERT — INTERACTION

            We are not checking SQLite here.

            This is a PatientService UNIT test, so we check whether
            PatientService told its repository to add the Patient.
        */
        Assert.True(
            fakeRepository.AddPatientCalled);

        /*
            ASSERT — DATA PASSED TO THE DEPENDENCY

            The fake also remembers which Patient object was passed
            to AddPatient().

            This lets us verify that PatientService passed the expected
            Patient to its repository dependency.
        */
        Assert.Equal(
            "9434765919",
            fakeRepository.AddedPatient?.NHSNumber);
        /*
            ASSERT — PERSISTENCE REQUEST

            The repository stages the new Patient, but the application
            service is responsible for requesting that changes are saved.

            Verify that PatientService called SaveChanges().
        */
        Assert.True(
            fakeRepository.SaveChangesCalled);
    }


}
