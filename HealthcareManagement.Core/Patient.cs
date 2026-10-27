public class Patient
{
    public string NHSNumber { get; private set; }
    public string FirstName { get; private set; }

    public string LastName { get; private set; }


    public Patient(string nhsNumber, string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(nhsNumber))
        {
            throw new ArgumentException("NHSNumber is required");
        }

        if (nhsNumber.Length != 10 || !nhsNumber.All(char.IsDigit))
        {
            throw new ArgumentException("NHSNumber must contain exactly 10 digits");
        }


        NHSNumber = nhsNumber;

        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new ArgumentException("FirstName is required");
        }
        FirstName = firstName;

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new ArgumentException("LastName is required");
        }
        LastName = lastName;
    }


    // ADD THIS CONSTRUCTOR HERE
    private Patient()
    {
        NHSNumber = "";
        FirstName = "";
        LastName = "";
    }

    public void ChangeName(string newFirstName, string newLastName)
    {
        if (string.IsNullOrWhiteSpace(newFirstName))
        {
            throw new ArgumentException("FirstName is required");
        }


        if (string.IsNullOrWhiteSpace(newLastName))
        {
            throw new ArgumentException("Last Name is required");
        }

        FirstName = newFirstName;

        LastName = newLastName;
    }
}