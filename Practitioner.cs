public class Practitioner
{
    public string PractitionerId { get; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }

    public Practitioner(string practitionerId, string firstName, string lastName)
    {
        if (string.IsNullOrWhiteSpace(practitionerId))
        {
            throw new ArgumentException("PractitionerId is required");
        }
        PractitionerId = practitionerId;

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
}