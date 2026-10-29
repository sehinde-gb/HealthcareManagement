using HealthcareManagement.Api;

namespace HealthcareManagement.Tests.Services;


public class PatientServiceTests
{
    [Fact]
  /*   FindPatient  _  PatientExists  _  ReturnsPatient
            ↑                ↑                 ↑
         METHOD          SCENARIO          EXPECTED */
    public void FindPatient_PatientExists_ReturnsPatient()
    {

        // Arrange 
        
        var patient = new Patient("9434765919", "Sarah", "Jones");
        
        var fakeRepository = new FakePatientRepository();

        fakeRepository.PatientToReturn = patient;

        var service = new PatientService(fakeRepository);

        // Act
        Patient? result = service.FindPatient("9434765919");

        // Assert
        Assert.Equal("9434765919", result?.NHSNumber);
    }


    [Fact]

    public void FindPatient_PatientNotFound_ReturnsNull()
    {
        // ARRANGE
        var fakeRepository = new FakePatientRepository();

        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        // ACT
        Patient? result = service.FindPatient("9434765919");

        // ASSERT
        Assert.Null(result);
    }


    [Fact]
    public void ChangePatientName_PatientNotFound_ThrowsArgumentException()
    {
        // Arrange
        var fakeRepository = new FakePatientRepository();

        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        // Act
        Action act = () => service.ChangePatientName("9434765919", "Sarah", "Williams");

        // Assert
        Assert.Throws<ArgumentException>(act);
    }

    [Fact]
    public void ChangePatientName_PatientExists_ChangesPatientName()
    {
        // Arrange
        var patient = new Patient("9434765919", "Sarah", "Jones");

        var fakeRepository = new FakePatientRepository();
        fakeRepository.PatientToReturn = patient;

        var service = new PatientService(fakeRepository);

        // Act
        service.ChangePatientName("9434765919", "Sarah", "Williams");


        // Assert checks the property on the patient object
        Assert.Equal("Williams", patient.LastName);
        Assert.True(fakeRepository.SaveChangesCalled);
    }


   [Fact]
    public void DeletePatient_PatientExists_RemovesPatient()
    {
        // Arrange
        var patient = new Patient("9434765919", "Sarah", "Jones");

        var fakeRepository = new FakePatientRepository();
        fakeRepository.PatientToReturn = patient;

        var service = new PatientService(fakeRepository);

        // Act 
        service.DeletePatient("9434765919");

        // Assert
        Assert.True(fakeRepository.RemovePatientCalled);
        Assert.True(fakeRepository.SaveChangesCalled);
    }

   


    [Fact]
    public void DeletePatient_PatientNotFound_ThrowsArgumentException()
    {
        // Arrange
        var fakeRepository = new FakePatientRepository();
        fakeRepository.PatientToReturn = null;

        var service = new PatientService(fakeRepository);

        // Act
        Action act = () =>
            service.DeletePatient("9434765919");

        // Assert
        Assert.Throws<ArgumentException>(act);
       
    }

    [Fact]
    public void RegisterPatient_AddsPatient()
    {
        // Arrange
        var patient = new Patient("9434765919", "Sarah", "Jones");

        var fakeRepository = new FakePatientRepository();

        var service = new PatientService(fakeRepository);

        // Act
        service.RegisterPatient(patient);

        // Assert
        Assert.True(fakeRepository.AddPatientCalled);

        Assert.Equal("9434765919",fakeRepository.AddedPatient?.NHSNumber);
    }
}