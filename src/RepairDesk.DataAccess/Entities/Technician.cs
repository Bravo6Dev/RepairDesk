namespace RepairDesk.DataAccess.Entities;

/// <summary>A repair worker as a business record (not a login account). There is deliberately no active flag.</summary>
public class Technician
{
    public const int MaxFullNameLength = 150;
    public const int MaxPhoneLength = 30;
    public const int MaxSpecializationLength = 150;

    private Technician()
    {
        FullName = string.Empty;
        Phone = string.Empty;
        Specialization = string.Empty;
    }

    public int Id { get; private set; }
    public string FullName { get; private set; }
    public string Phone { get; private set; }
    public string Specialization { get; private set; }

    public static Technician Create(string fullName, string phone, string specialization)
    {
        var technician = new Technician();
        technician.Update(fullName, phone, specialization);
        return technician;
    }

    /// <summary>Validates everything first, so a failure leaves the entity unchanged.</summary>
    public void Update(string fullName, string phone, string specialization)
    {
        var validName = Field.Required(fullName, MaxFullNameLength, nameof(fullName));
        var validPhone = Field.Required(phone, MaxPhoneLength, nameof(phone));
        var validSpecialization = Field.Required(specialization, MaxSpecializationLength, nameof(specialization));

        FullName = validName;
        Phone = validPhone;
        Specialization = validSpecialization;
    }
}
