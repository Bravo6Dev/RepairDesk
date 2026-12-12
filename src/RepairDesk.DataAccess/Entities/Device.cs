namespace RepairDesk.DataAccess.Entities;

public class Device
{
    public const int MaxBrandLength = 80;
    public const int MaxModelLength = 120;
    public const int MaxSerialNumberLength = 100;
    public const int MaxNotesLength = 1000;

    private Device()
    {
        Brand = string.Empty;
        Model = string.Empty;
        Customer = null!;
    }

    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public Customer Customer { get; private set; }
    public DeviceType Type { get; private set; }
    public string Brand { get; private set; }
    public string Model { get; private set; }
    public string? SerialNumber { get; private set; }
    public string? Notes { get; private set; }

    public static Device Create(
        int customerId, DeviceType type, string brand, string model, string? serialNumber, string? notes)
    {
        var device = new Device { CustomerId = customerId };
        device.Update(type, brand, model, serialNumber, notes);
        return device;
    }

    /// <summary>Validates everything first, so a failure leaves the entity unchanged. The owner never changes.</summary>
    public void Update(DeviceType type, string brand, string model, string? serialNumber, string? notes)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Unknown device type.", nameof(type));
        }

        var validBrand = Field.Required(brand, MaxBrandLength, nameof(brand));
        var validModel = Field.Required(model, MaxModelLength, nameof(model));
        var validSerial = Field.Optional(serialNumber, MaxSerialNumberLength, nameof(serialNumber));
        var validNotes = Field.Optional(notes, MaxNotesLength, nameof(notes));

        Type = type;
        Brand = validBrand;
        Model = validModel;
        SerialNumber = validSerial;
        Notes = validNotes;
    }
}
