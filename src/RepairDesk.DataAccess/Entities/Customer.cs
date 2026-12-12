namespace RepairDesk.DataAccess.Entities;

public class Customer
{
    public const int MaxFullNameLength = 150;
    public const int MaxPhoneLength = 30;
    public const int MaxEmailLength = 150;
    public const int MaxAddressLength = 300;
    public const int MaxNotesLength = 1000;

    private readonly List<Device> _devices = [];

    private Customer()
    {
        FullName = string.Empty;
        Phone = string.Empty;
    }

    public int Id { get; private set; }
    public string FullName { get; private set; }
    public string Phone { get; private set; }
    public string? Email { get; private set; }
    public string? Address { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<Device> Devices => _devices.AsReadOnly();

    public static Customer Create(
        string fullName, string phone, string? email, string? address, string? notes, DateTime createdAtUtc)
    {
        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Timestamp must be UTC.", nameof(createdAtUtc));
        }

        var customer = new Customer { CreatedAt = createdAtUtc };
        customer.Update(fullName, phone, email, address, notes);
        return customer;
    }

    /// <summary>Validates everything first, so a failure leaves the entity unchanged.</summary>
    public void Update(string fullName, string phone, string? email, string? address, string? notes)
    {
        var validName = Field.Required(fullName, MaxFullNameLength, nameof(fullName));
        var validPhone = Field.Required(phone, MaxPhoneLength, nameof(phone));
        var validEmail = Field.Optional(email, MaxEmailLength, nameof(email));
        var validAddress = Field.Optional(address, MaxAddressLength, nameof(address));
        var validNotes = Field.Optional(notes, MaxNotesLength, nameof(notes));

        FullName = validName;
        Phone = validPhone;
        Email = validEmail;
        Address = validAddress;
        Notes = validNotes;
    }
}
