using HealthcareManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.Tests.Integration;

/*
    PATIENT REPOSITORY INTEGRATION TESTS
    ====================================

    These are INTEGRATION tests for PatientRepository.

    Unlike the PatientService unit tests, these tests do NOT use
    FakePatientRepository.

    The boundary being tested is:

        PatientRepository
              ↓
        HealthcareDbContext
              ↓
            EF Core
              ↓
            SQLite
              ↓
        integration-test.db

    This means several real components are working together.

    The main question is:

        "Can PatientRepository correctly persist and retrieve
         Patient data through EF Core and SQLite?"

    These tests cover the main persistence operations:

        CREATE
        UPDATE
        DELETE
*/

public class PatientRepositoryTests
{
    [Fact]
    public void AddedPatient_PatientAdded_CanRetrievePatient()
    {
        // ARRANGE

        /*
            DbContextOptions tells HealthcareDbContext HOW it should
            connect to its database.

            Here the test itself creates the options and tells EF Core:

                Use SQLite
                    ↓
                Data Source = integration-test.db

            Compare this with the normal application where Program.cs
            configures these options through dependency injection.
        */
        var options =
            new DbContextOptionsBuilder<HealthcareDbContext>()
                .UseSqlite("Data Source=integration-test.db")
                .Options;

        /*
            Create the real HealthcareDbContext using the test options.

            This follows the same mechanism used by the application:

                options
                   ↓
                HealthcareDbContext(options)
                   ↓
                base(options)
                   ↓
                EF Core
                   ↓
                SQLite
        */
        var context =
            new HealthcareDbContext(options);

        /*
            TEST ISOLATION

            EnsureDeleted()
                removes the previous test database and its data.

            EnsureCreated()
                creates the database/schema required for this test.

            Together they give the test a known clean starting state.

            Important:

                EnsureCreated() alone does NOT remove old data.
        */
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();

        /*
            This is the REAL PatientRepository.

            It receives the real HealthcareDbContext rather than a fake.
        */
        var repository =
            new PatientRepository(context);

        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        // ACT

        /*
            AddPatient() tells the repository/EF Core that this Patient
            should be added.

            SaveChanges() persists the change to SQLite.

                C# Patient object
                       ↓
                AddPatient()
                       ↓
                EF Core tracking
                       ↓
                SaveChanges()
                       ↓
                SQLite INSERT
        */
        repository.AddPatient(patient);
        repository.SaveChanges();

        /*
            Retrieve the Patient through the repository.

            This checks that the repository can find the Patient after
            it has been added.
        */
        Patient? result =
            repository.FindPatient("9434765919");

        // ASSERT

        Assert.NotNull(result);

        Assert.Equal(
            "9434765919",
            result.NHSNumber);
    }


    [Fact]
    public void ChangeName_PatientExists_UpdatedNameCanBeRetrieved()
    {
        // ARRANGE

        var options =
            new DbContextOptionsBuilder<HealthcareDbContext>()
                .UseSqlite("Data Source=integration-test.db")
                .Options;

        var context =
            new HealthcareDbContext(options);

        // Start this test with a clean SQLite database.
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();

        var repository =
            new PatientRepository(context);

        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        /*
            Establish the BEFORE state in SQLite:

                9434765919 | Sarah | Jones
        */
        repository.AddPatient(patient);
        repository.SaveChanges();

        // ACT

        /*
            ChangeName() changes the Patient object:

                Sarah Jones
                    ↓
                Sarah Williams

            EF Core is tracking this Patient through the original context.
        */
        patient.ChangeName(
            "Sarah",
            "Williams");

        /*
            Persist the UPDATE.

            Without SaveChanges(), changing the C# object would not by
            itself prove that SQLite had been updated.
        */
        repository.SaveChanges();


        /*
            INDEPENDENT PERSISTENCE VERIFICATION
            ====================================

            This is an important testing pattern.

            We create a NEW HealthcareDbContext object:

                context
                    = HealthcareDbContext object #1

                verificationContext
                    = HealthcareDbContext object #2

            Both contexts use the SAME options:

                Data Source = integration-test.db

            Therefore:

                DIFFERENT DbContext objects
                         ↓
                    SAME database

            Why do this?

            The original context is already tracking the Patient object.

            If we only inspected that same tracked object, we could prove
            that the C# object changed, but that would be weaker evidence
            that the UPDATE was really persisted.

            The fresh context independently reads the state back from the
            same SQLite database.
        */
        var verificationContext =
            new HealthcareDbContext(options);

        var verificationRepository =
            new PatientRepository(verificationContext);

        Patient? result =
            verificationRepository.FindPatient("9434765919");

        // ASSERT

        Assert.NotNull(result);

        /*
            This assertion is now based on a Patient retrieved through
            the fresh verification context.

            Therefore it provides evidence that "Williams" was persisted
            to the database.
        */
        Assert.Equal(
            "Williams",
            result.LastName);
    }


    [Fact]
    public void RemovePatient_PatientExists_PatientCannotBeRetrieved()
    {
        // ARRANGE

        var options =
            new DbContextOptionsBuilder<HealthcareDbContext>()
                .UseSqlite("Data Source=integration-test.db")
                .Options;

        var context =
            new HealthcareDbContext(options);

        // Give this test a clean database and schema.
        context.Database.EnsureDeleted();
        context.Database.EnsureCreated();

        var repository =
            new PatientRepository(context);

        var patient =
            new Patient(
                "9434765919",
                "Sarah",
                "Jones");

        /*
            Establish the BEFORE state:

                SQLite
                  ↓
                9434765919 | Sarah | Jones
        */
        repository.AddPatient(patient);
        repository.SaveChanges();

        // ACT

        /*
            Tell the repository to remove the Patient.

            SaveChanges() is required to persist the DELETE to SQLite.

                RemovePatient()
                      ↓
                EF Core marks/removes entity
                      ↓
                SaveChanges()
                      ↓
                SQLite DELETE
        */
        repository.RemovePatient(patient);
        repository.SaveChanges();


        /*
            Again, use a DIFFERENT HealthcareDbContext object to
            independently inspect the SAME database.

                original context
                       ↓
                DbContext object #1
                       ↓
                integration-test.db

                verificationContext
                       ↓
                DbContext object #2
                       ↓
                integration-test.db
        */
        var verificationContext =
            new HealthcareDbContext(options);

        var verificationRepository =
            new PatientRepository(verificationContext);

        Patient? result =
            verificationRepository.FindPatient("9434765919");

        // ASSERT

        /*
            FindPatient() returning null through the fresh context proves
            that the Patient can no longer be retrieved from the persisted
            database state.
        */
        Assert.Null(result);
    }
}