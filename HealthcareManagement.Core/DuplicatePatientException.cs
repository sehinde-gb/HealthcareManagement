using System;


public class DuplicatePatientException : Exception
{

    public DuplicatePatientException(string message)
        : base(message)
    {
        
    }     

}
