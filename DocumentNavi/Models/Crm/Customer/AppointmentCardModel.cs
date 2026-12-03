using Razor.Components.GenericCalendar;

namespace DocumentNavi.Models.Crm.Customer;

/// <summary>
/// Represents an appointment entry rendered as a card in the generic calendar.
/// </summary>
public sealed class AppointmentCardModel
{
    /// <summary>
    /// Gets or sets the title displayed for the appointment.
    /// </summary>
    [CalendarField(CalendarFieldRole.Title)]
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the start date and time of the appointment.
    /// </summary>
    [CalendarField(CalendarFieldRole.Start)]
    public DateTime Start { get; set; }

    /// <summary>
    /// Gets or sets the end date and time of the appointment.
    /// </summary>
    [CalendarField(CalendarFieldRole.End)]
    public DateTime End { get; set; }

    /// <summary>
    /// Gets or sets the name of the booked service.
    /// </summary>
    [CalendarField(CalendarFieldRole.Detail, DisplayName = "Service")]
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the notes associated with the appointment.
    /// </summary>
    [CalendarField(CalendarFieldRole.Detail, DisplayName = "Notes")]
    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the identifier of the customer.
    /// </summary>
    [CalendarField(CalendarFieldRole.CustomerId)]
    public int CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the employee.
    /// </summary>
    [CalendarField(CalendarFieldRole.EmployeeId)]
    public int EmployeeId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the time slot is blocked.
    /// </summary>
    [CalendarField(CalendarFieldRole.Blocked)]
    public bool IsBlocked { get; set; }
}