using RepairDesk.DataAccess.Entities;

namespace RepairDesk.Business;

/// <summary>Arabic user-facing messages shared by services.</summary>
internal static class Messages
{
    public const string InvalidCredentials = "رقم الهاتف أو كلمة المرور غير صحيحة.";
    public const string DisplayNameRequired = "الاسم الكامل مطلوب.";
    public static readonly string DisplayNameTooLong = $"الاسم الكامل يجب ألا يتجاوز {StaffAccount.MaxDisplayNameLength} حرفًا.";
    public static readonly string PasswordLength =
        $"كلمة المرور يجب أن تكون بين {StaffAccount.MinPasswordLength} و{StaffAccount.MaxPasswordLength} حرفًا.";
    public const string PasswordsMismatch = "كلمتا المرور غير متطابقتين.";
    public const string PasswordChangeReused = "يجب أن تختلف كلمة المرور الجديدة عن كلمة المرور الحالية.";
    public const string StaffAccountNotFound = "حساب الموظف غير موجود.";
    public const string AccountAlreadyExists = "تم إنشاء حساب مسبقًا. استخدم تسجيل الدخول.";
    public const string PhoneNumberTaken = "رقم الهاتف مستخدم مسبقًا.";
    public const string IncorrectCurrentPassword = "كلمة المرور الحالية غير صحيحة.";
    public const string InvalidPhoneNumber = "أدخل رقم هاتف ليبيًا من 10 أرقام يبدأ بـ 091 أو 092 أو 093 أو 094.";

    // Demo seed
    public const string SeedNeedsStaffAccount = "أنشئ أول حساب موظف (شغّل التطبيق وأكمل الإعداد الأول) قبل تعبئة البيانات التجريبية.";
    public const string DemoDataAlreadyExists = "تحتوي قاعدة البيانات على بيانات مسبقًا. تُضاف البيانات التجريبية إلى قاعدة فارغة فقط.";

    // Customers and devices
    public const string CustomerNotFound = "العميل غير موجود. ربما تم حذفه. حدّث القائمة وحاول مرة أخرى.";
    public const string DeviceNotFound = "الجهاز غير موجود. ربما تم حذفه. حدّث القائمة وحاول مرة أخرى.";
    public const string ConcurrencyConflict = "تم تعديل هذا السجل من مستخدم آخر. تم تحديث البيانات المعروضة، راجعها ثم أعد المحاولة.";
    public const string InvalidProfilePhoto = "تعذر قراءة الصورة. اختر ملف JPEG أو PNG صالحًا.";
    public const string ProfilePhotoTooLarge = "يجب ألا يتجاوز حجم الصورة ٥ ميغابايت.";
    public const string ProfilePhotoDimensionsTooLarge = "يجب ألا يتجاوز عرض الصورة أو ارتفاعها ٤٠٩٦ بكسل.";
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

    // Inventory
    public const string SparePartNotFound = "القطعة غير موجودة. ربما تم حذفها. حدّث القائمة وحاول مرة أخرى.";
    public const string SkuAlreadyExists = "رمز SKU مستخدم لقطعة أخرى. اختر رمزًا مختلفًا.";
    public const string SparePartHasMovements = "لا يمكن حذف القطعة لأن لها حركات مخزون مسجلة. يبقى السجل محفوظًا.";
    public const string InsufficientStock = "الكمية المتوفرة لا تكفي. لا يمكن أن يصبح المخزون سالبًا.";
    public const string AdjustmentDeltaInvalid = "مقدار التسوية يجب ألا يكون صفرًا وألا يتجاوز الحد الأقصى للمخزون.";
    public static readonly string SparePartNameInvalid = $"اسم القطعة مطلوب ولا يتجاوز {SparePart.MaxNameLength} حرفًا.";
    public static readonly string SparePartSkuInvalid = $"رمز SKU مطلوب ولا يتجاوز {SparePart.MaxSkuLength} حرفًا.";
    public static readonly string SparePartCategoryInvalid = $"الفئة مطلوبة ولا تتجاوز {SparePart.MaxCategoryLength} حرفًا.";
    public const string PurchasePriceInvalid = "سعر الشراء يجب أن يكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public const string SellingPriceInvalid = "سعر البيع يجب أن يكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public static readonly string MinStockInvalid = $"الحد الأدنى للمخزون يجب أن يكون بين 0 و{SparePart.MaxQuantity}.";
    public static readonly string OpeningQuantityInvalid = $"الكمية الافتتاحية يجب أن تكون بين 0 و{SparePart.MaxQuantity}.";
    public static readonly string StockInQuantityInvalid = $"الكمية يجب أن تكون عددًا موجبًا وألا يتجاوز المخزون {SparePart.MaxQuantity}.";
    public static readonly string MovementReasonInvalid = $"السبب مطلوب ولا يتجاوز {StockMovement.MaxReasonLength} حرفًا.";

    public static string ForInvalidSparePartArgument(ArgumentException exception) => exception.ParamName switch
    {
        "name" => SparePartNameInvalid,
        "sku" => SparePartSkuInvalid,
        "category" => SparePartCategoryInvalid,
        "purchasePrice" => PurchasePriceInvalid,
        "sellingPrice" => SellingPriceInvalid,
        "minStock" => MinStockInvalid,
        "openingQuantity" => OpeningQuantityInvalid,
        "quantity" => StockInQuantityInvalid,
        "reason" => MovementReasonInvalid,
        "delta" => AdjustmentDeltaInvalid,
        _ => UnexpectedInput,
    };

    public static readonly string CustomerNameInvalid = $"اسم العميل مطلوب ولا يتجاوز {Customer.MaxFullNameLength} حرفًا.";
    public static readonly string CustomerPhoneInvalid = $"رقم الهاتف مطلوب ولا يتجاوز {Customer.MaxPhoneLength} حرفًا.";
    public static readonly string CustomerEmailInvalid = $"البريد الإلكتروني لا يتجاوز {Customer.MaxEmailLength} حرفًا.";
    public static readonly string CustomerAddressInvalid = $"العنوان لا يتجاوز {Customer.MaxAddressLength} حرفًا.";
    public const string DeviceTypeInvalid = "نوع الجهاز غير صالح.";
    public static readonly string DeviceBrandInvalid = $"الماركة مطلوبة ولا تتجاوز {Device.MaxBrandLength} حرفًا.";
    public static readonly string DeviceModelInvalid = $"الموديل مطلوب ولا يتجاوز {Device.MaxModelLength} حرفًا.";
    public const string NotesTooLong = "الملاحظات طويلة جدًا.";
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
        "notes" => NotesTooLong,
        _ => UnexpectedInput,
    };

    // Repairs
    public const string RepairNotFound = "أمر الإصلاح غير موجود. حدّث القائمة وحاول مرة أخرى.";
    public const string DeviceHasActiveRepair = "لهذا الجهاز أمر إصلاح نشط بالفعل. أنهِه أو ألغِه قبل استلام الجهاز من جديد.";
    public const string InvalidRepairTransition = "هذا الإجراء غير مسموح في الحالة الحالية لأمر الإصلاح. حدّث البيانات وراجع الحالة.";
    public const string RepairReferenceMissing = "الجهاز أو الفني المحدد لم يعد موجودًا. حدّث البيانات وحاول مرة أخرى.";
    public const string DiagnosisRequired = "يجب تسجيل التشخيص والتكلفة التقديرية قبل الإرسال للموافقة.";
    public const string TechnicianRequired = "يجب تعيين فني قبل اعتماد التقدير وبدء العمل.";
    public static readonly string ReportedIssueInvalid = $"وصف المشكلة مطلوب ولا يتجاوز {RepairOrder.MaxReportedIssueLength} حرفًا.";
    public static readonly string DiagnosisInvalid = $"التشخيص مطلوب ولا يتجاوز {RepairOrder.MaxDiagnosisLength} حرفًا.";
    public const string EstimateInvalid = "التكلفة التقديرية يجب أن تكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public const string ApprovedAmountInvalid = "المبلغ المعتمد يجب أن يكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public static readonly string RepairReasonInvalid = $"السبب مطلوب ولا يتجاوز {RepairOrder.MaxReasonLength} حرفًا.";
    public const string PartNotUsed = "هذه القطعة غير مستخدمة في أمر الإصلاح هذا.";
    public const string ReturnExceedsConsumed = "لا يمكن إرجاع كمية أكبر من الكمية المستهلكة.";
    public const string RepairAlreadyInvoiced = "تم إصدار فاتورة لأمر الإصلاح هذا، ولا يمكن تعديله.";
    public const string PartQuantityInvalid = "الكمية يجب أن تكون عددًا صحيحًا موجبًا.";
    public const string ReturnLinesInvalid = "كل قطعة تُرجَع مرة واحدة بكمية موجبة.";
    public const string LaborCostInvalid = "تكلفة العمالة يجب أن تكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public static readonly string ApprovalNoteInvalid = $"الملاحظة لا تتجاوز {RepairApproval.MaxNoteLength} حرفًا.";

    public static string ForInvalidRepairArgument(ArgumentException exception) => exception.ParamName switch
    {
        "reportedIssue" => ReportedIssueInvalid,
        "diagnosis" => DiagnosisInvalid,
        "estimatedCost" => EstimateInvalid,
        "amount" => ApprovedAmountInvalid,
        "quantity" => PartQuantityInvalid,
        "returns" => ReturnLinesInvalid,
        "laborCost" => LaborCostInvalid,
        "reason" => RepairReasonInvalid,
        "note" => ApprovalNoteInvalid,
        _ => UnexpectedInput,
    };

    // Reports
    public const string InvalidDateRange = "تاريخ النهاية لا يمكن أن يسبق تاريخ البداية.";

    // Billing
    public const string InvoiceNotFound = "الفاتورة غير موجودة. حدّث البيانات وحاول مرة أخرى.";
    public const string DiscountExceedsSubtotal = "الخصم لا يمكن أن يتجاوز المجموع الفرعي للفاتورة.";
    public const string ReapprovalRequired =
        "التكلفة الفعلية بعد الخصم تتجاوز المبلغ المعتمد الأخير. سجّل موافقة جديدة من العميل أو زد الخصم قبل إصدار الفاتورة.";
    public const string PaymentExceedsOutstanding = "المبلغ يتجاوز الرصيد المتبقي على الفاتورة.";
    public const string InvoiceRequired = "يجب إصدار فاتورة قبل تسليم الجهاز.";
    public const string InvoiceNotPaid = "لا يمكن تسليم الجهاز قبل سداد الفاتورة بالكامل.";
    public const string DiscountInvalid = "الخصم يجب أن يكون رقمًا غير سالب بثلاث خانات عشرية كحد أقصى.";
    public const string PaymentAmountInvalid = "مبلغ الدفعة يجب أن يكون رقمًا موجبًا بثلاث خانات عشرية كحد أقصى.";

    public static string ForInvalidBillingArgument(ArgumentException exception) => exception.ParamName switch
    {
        "discount" => DiscountInvalid,
        "amount" => PaymentAmountInvalid,
        _ => UnexpectedInput,
    };

    public const string UnexpectedInput = "البيانات المدخلة غير صالحة.";
}
