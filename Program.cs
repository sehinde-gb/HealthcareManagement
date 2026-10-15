Patient patient = new Patient("9434765919", "Sarah", "Jones");
Console.WriteLine(patient.FirstName);
patient.ChangeName("Sarah", "Williams");
Console.WriteLine(patient.LastName);
PatientRegistry registry = new PatientRegistry();
registry.AddPatient(patient);
Console.WriteLine(registry.Patients.Count);

Patient patient3 =
    new Patient("1112223334", "David", "Williams");
registry.AddPatient(patient3);
Patient? foundPatient = registry.FindPatient("9434765919");
if (foundPatient != null)
{
    Console.WriteLine(foundPatient.FirstName);
}

IReadOnlyList<Patient> matchingPatients =
    registry.FindPatientsByLastName("Williams");

Console.WriteLine(matchingPatients.Count);

registry.RemovePatient("1112223334");

Console.WriteLine(registry.Patients.Count);

Practitioner practitioner =
    new Practitioner("PRAC001", "James", "Taylor");

Appointment appointment = new Appointment(patient, practitioner, new DateTime(2026, 10, 20, 10, 30, 0));

Console.WriteLine(appointment.Patient.FirstName);
Console.WriteLine(appointment.Practitioner.LastName);
appointment.Reschedule(
    new DateTime(2026, 10, 21, 14, 0, 0));
Console.WriteLine(appointment.ScheduledAt);

appointment.Complete();
Console.WriteLine(appointment.Status);

AppointmentBook appointmentBook = new AppointmentBook();
appointmentBook.AddAppointment(appointment);
Console.WriteLine(appointmentBook.Appointments.Count);
IReadOnlyList<Appointment> patientAppointments = appointmentBook.FindAppointmentsForPatient("9434765919");
Console.WriteLine(patientAppointments.Count);

Appointment cancelledAppointment = new Appointment(
    patient3,
    practitioner,
    new DateTime(2026, 10, 22, 10, 0, 0));

appointmentBook.AddAppointment(cancelledAppointment);

cancelledAppointment.Cancel();

Appointment replacementAppointment = new Appointment(
    patient3,
    practitioner,
    new DateTime(2026, 10, 22, 10, 0, 0));

appointmentBook.AddAppointment(replacementAppointment);

IReadOnlyList<Appointment> scheduledAppointments = appointmentBook.FindScheduledAppointments();
Console.WriteLine(scheduledAppointments.Count);

IReadOnlyList<Appointment> practitionerAppointments = appointmentBook.FindAppointmentsForPractitioner("PRAC001");
Console.WriteLine(practitionerAppointments.Count);



appointmentBook.RescheduleAppointment(
    replacementAppointment,
    new DateTime(2026, 10, 22, 11, 0, 0));

Console.WriteLine(replacementAppointment.ScheduledAt);


