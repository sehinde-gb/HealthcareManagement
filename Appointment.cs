public class Appointment
{
    public Patient Patient { get; }
    public Practitioner Practitioner { get; }

    public DateTime ScheduledAt { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public Appointment(Patient patient, Practitioner practitioner, DateTime scheduledAt)
    {

        if (patient == null)
        {
            throw new ArgumentException("Patient is required");
        }


        if (practitioner == null)
        {
            throw new ArgumentException("Practitioner is required");
        }

        if (scheduledAt < DateTime.Now)
        {
            throw new ArgumentException("Appointment cannot be scheduled in the past");
        }


        Patient = patient;

        Practitioner = practitioner;

        ScheduledAt = scheduledAt;

        Status = AppointmentStatus.Scheduled;

    }

    public void Reschedule(DateTime newScheduledAt)
    {
        if (newScheduledAt < DateTime.Now)
        {
            throw new ArgumentException("Appointment cannot be scheduled in the past");
        }

        ScheduledAt = newScheduledAt;
    }


    public void Complete()
    {
        if (Status == AppointmentStatus.Cancelled)
        {
            throw new InvalidOperationException("A cancelled appointment cannot be completed");
        }

        Status = AppointmentStatus.Completed;
    }


    public void Cancel()
    {
        if (Status == AppointmentStatus.Completed)
        {
            throw new InvalidOperationException(
                "A completed appointment cannot be cancelled");
        }

        Status = AppointmentStatus.Cancelled;
    }

}