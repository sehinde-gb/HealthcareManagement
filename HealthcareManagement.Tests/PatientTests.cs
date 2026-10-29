namespace HealthcareManagement.Tests;

public class PatientTests
{
    [Fact]
    public void ChangeName_ChangePatientName()
    {
        // Arrange
        var patient = new Patient("9434765919", "Sarah", "Jones");

        // Act
        patient.ChangeName("Sarah", "Williams");

        // Assert
        Assert.Equal("Sarah", patient.FirstName);
        Assert.Equal("Williams", patient.LastName);

    }


    [Fact]
    public void ChangeName_BlankFirstName_ThrowArgumentException()
    {
        // Arrange
        var patient = new Patient("9434765919", "Sarah", "Jones");


        // Act & Assert
        Assert.Throws<ArgumentException>(() => 
                patient.ChangeName("", "Williams"));

    
    }


   
    [Fact]
    public void Constructor_BlankFirstName_ThrowsArgumentException()
    {
        // Act

        // Action is a C# type that can hold code to be executed later.
        // () => defines the code we want to execute, but does NOT execute it yet.
        // When this action is eventually executed, it will try to create
        // a Patient with an invalid blank FirstName.
        // We use a lamda to slow down the execution of the code to create a new Patient.

        Action act = () => new Patient("9434765919", "", "Jones");

        // Assert

        // xUnit executes the action stored in 'act'.
        // The test passes if executing that action throws ArgumentException.
        Assert.Throws<ArgumentException>(act);
    }
}
