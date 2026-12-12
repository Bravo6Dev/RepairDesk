using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Arabic user-facing messages shared by services.</summary>
internal static class Messages
{
    public const string InvalidCredentials = "اسم المستخدم أو كلمة المرور غير صحيحة.";
    public const string UsernameRequired = "اسم المستخدم مطلوب.";
    public static readonly string UsernameTooLong = $"اسم المستخدم يجب ألا يتجاوز {StaffAccount.MaxUsernameLength} حرفًا.";
    public static readonly string PasswordLength =
        $"كلمة المرور يجب أن تكون بين {StaffAccount.MinPasswordLength} و{StaffAccount.MaxPasswordLength} حرفًا.";
    public const string PasswordsMismatch = "كلمتا المرور غير متطابقتين.";
    public const string AccountAlreadyExists = "تم إنشاء حساب مسبقًا. استخدم تسجيل الدخول.";
    public const string UsernameTaken = "اسم المستخدم مستخدم مسبقًا.";

    // Customers and devices
    public const string CustomerNotFound = "العميل غير موجود. ربما تم حذفه. حدّث القائمة وحاول مرة أخرى.";
    public const string DeviceNotFound = "الجهاز غير موجود. ربما تم حذفه. حدّث القائمة وحاول مرة أخرى.";
    public const string ConcurrencyConflict = "تم تعديل هذا السجل من مستخدم آخر. تم تحديث البيانات المعروضة، راجعها ثم أعد المحاولة.";
    public const string CustomerHasDevices =
        "لا يمكن حذف العميل لأن لديه أجهزة مسجلة. احذف أجهزته أولًا (الأجهزة التي لا تملك سجل صيانة).";
    public const string DeviceHasRepairs = "لا يمكن حذف الجهاز لأن له سجل صيانة. يبقى السجل محفوظًا.";

    // Technicians
    public const string TechnicianNotFound = "الفني غير موجود. ربما تم حذفه. حدّث القائمة وحاول مرة أخرى.";
    public const string TechnicianHasRepairs = "لا يمكن حذف الفني لأنه مرتبط بأوامر إصلاح. يبقى السجل محفوظًا.";
    public static readonly string TechnicianNameInvalid = $"اسم الفني مطلوب ولا يتجاوز {Technician.MaxFullNameLength} حرفًا.";
    public static readonly string TechnicianPhoneInvalid = $"رقم الهاتف مطلوب ولا يتجاوز {Technician.MaxPhoneLength} حرفًا.";
    public static readonly string TechnicianSpecializationInvalid =
        $"التخصص مطلوب ولا يتجاوز {Technician.MaxSpecializationLength} حرفًا.";

    /// <summary>Technician counterpart of <see cref="ForInvalidArgument"/> (the field names overlap with customers').</summary>
    public static string ForInvalidTechnicianArgument(ArgumentException exception) => exception.ParamName switch
    {
        "fullName" => TechnicianNameInvalid,
        "phone" => TechnicianPhoneInvalid,
        "specialization" => TechnicianSpecializationInvalid,
        _ => UnexpectedInput,
    };

    public static readonly string CustomerNameInvalid = $"اسم العميل مطلوب ولا يتجاوز {Customer.MaxFullNameLength} حرفًا.";
    public static readonly string CustomerPhoneInvalid = $"رقم الهاتف مطلوب ولا يتجاوز {Customer.MaxPhoneLength} حرفًا.";
    public static readonly string CustomerEmailInvalid = $"البريد الإلكتروني لا يتجاوز {Customer.MaxEmailLength} حرفًا.";
    public static readonly string CustomerAddressInvalid = $"العنوان لا يتجاوز {Customer.MaxAddressLength} حرفًا.";
    public const string DeviceTypeInvalid = "نوع الجهاز غير صالح.";
    public static readonly string DeviceBrandInvalid = $"الماركة مطلوبة ولا تتجاوز {Device.MaxBrandLength} حرفًا.";
    public static readonly string DeviceModelInvalid = $"الموديل مطلوب ولا يتجاوز {Device.MaxModelLength} حرفًا.";
    public static readonly string DeviceSerialInvalid = $"الرقم التسلسلي لا يتجاوز {Device.MaxSerialNumberLength} حرفًا.";

    /// <summary>Arabic message for an entity validation failure, identified by the offending parameter.</summary>
    public static string ForInvalidArgument(ArgumentException exception) => exception.ParamName switch
    {
        "fullName" => CustomerNameInvalid,
        "phone" => CustomerPhoneInvalid,
        "email" => CustomerEmailInvalid,
        "address" => CustomerAddressInvalid,
        "type" => DeviceTypeInvalid,
        "brand" => DeviceBrandInvalid,
        "model" => DeviceModelInvalid,
        "serialNumber" => DeviceSerialInvalid,
        "notes" => "الملاحظات طويلة جدًا.",
        _ => UnexpectedInput,
    };

    public const string UnexpectedInput = "البيانات المدخلة غير صالحة.";
}
