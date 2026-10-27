public class AppointmentBook
{
    private readonly List<Appointment> _appointments = new();
    public IReadOnlyList<Appointment> Appointments => _appointments;


    public void AddAppointment(Appointment appointment)
    {
        // CHECK 1: Practitioner double booking
        if (_appointments.Any(
            a => a.Practitioner.PractitionerId == appointment.Practitioner.PractitionerId &&
            a.ScheduledAt == appointment.ScheduledAt &&
            a.Status != AppointmentStatus.Cancelled
        ))
        {
            throw new InvalidOperationException("Practitioner is already booked at this time");
        }


        // CHECK 2: Patient double booking
        if (_appointments.Any(
            a => a.Patient.NHSNumber == appointment.Patient.NHSNumber &&
                a.ScheduledAt == appointment.ScheduledAt &&
                a.Status != AppointmentStatus.Cancelled
            ))
        {
            throw new InvalidOperationException("Patient is already booked at this time");
        }



        _appointments.Add(appointment);
    }


    public void RescheduleAppointment(Appointment appointment, DateTime newScheduledAt)
    {
        if (_appointments.Any(
            a => a != appointment &&
                 a.Practitioner.PractitionerId == appointment.Practitioner.PractitionerId &&
                 a.ScheduledAt == newScheduledAt &&
                 a.Status != AppointmentStatus.Cancelled))
        {
            throw new InvalidOperationException("Practitioner is already booked at this time");
        }

        if (_appointments.Any(
            a => a != appointment &&
                 a.Patient.NHSNumber == appointment.Patient.NHSNumber &&
                 a.ScheduledAt == newScheduledAt &&
                 a.Status != AppointmentStatus.Cancelled))
        {
            throw new InvalidOperationException("Patient is already booked at this time");
        }

        appointment.Reschedule(newScheduledAt);
    }

    public IReadOnlyList<Appointment> FindAppointmentsForPatient(string nhsNumber)
    {
        return _appointments
                .Where(a => a.Patient.NHSNumber == nhsNumber)
                .ToList();
    }

    public IReadOnlyList<Appointment> FindScheduledAppointments()
    {
        return _appointments
                .Where(a => a.Status == AppointmentStatus.Scheduled)
                .ToList();
    }

    public IReadOnlyList<Appointment> FindAppointmentsForPractitioner(string practitionerId)
    {
        return _appointments
                .Where(a => a.Practitioner.PractitionerId == practitionerId)
                .ToList();
    }

}