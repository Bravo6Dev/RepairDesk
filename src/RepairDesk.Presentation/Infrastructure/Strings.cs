using RepairDesk.DataAccess.Entities;
using RepairDesk.Presentation.Controls;

namespace RepairDesk.Presentation.Infrastructure;

/// <summary>All user-visible Arabic text of the Presentation layer lives here.</summary>
internal static class Strings
{
    public const string AppName = "RepairDesk";
    public const string AppSubtitle = "إدارة مركز الصيانة";
    public const string AppTitle = AppName + " - " + AppSubtitle;

    // Startup
    public const string StartupTitle = "بدء التشغيل";
    public const string StartupLoading = "جارٍ الاتصال بقاعدة البيانات…";
    public const string StartupErrorTitle = "تعذر تشغيل التطبيق";
    public const string StartupRetry = "إعادة المحاولة";
    public const string StartupExit = "إغلاق";
    public const string ConnectionMissing =
        "لم يتم تحديد سلسلة الاتصال بقاعدة البيانات.\r\n" +
        "اضبط متغير البيئة REPAIRDESK_CONNECTION (يلزم إغلاق التطبيق وتشغيله من جديد بعد تغييره) " +
        "أو user-secrets بالمفتاح ConnectionStrings:RepairDesk (يُعاد قراءته عند إعادة المحاولة)، كما هو موضح في ملف README.";
    public const string ConnectionInvalid =
        "سلسلة الاتصال بقاعدة البيانات غير صالحة.\r\n" +
        "راجع صيغة REPAIRDESK_CONNECTION أو user-secrets كما هو موضح في ملف README، ثم أعد المحاولة.";
    public const string DatabaseUnreachable =
        "تعذر الاتصال بقاعدة البيانات.\r\n" +
        "تأكد من تشغيل خادم PostgreSQL (حاوية Docker) ومن صحة المضيف والمنفذ واسم المستخدم وكلمة المرور واسم قاعدة البيانات، ثم أعد المحاولة.";
    public const string MigrationFailed =
        "تم الاتصال بقاعدة البيانات لكن تعذر تحديث بنيتها (الترحيلات).\r\n" +
        "تأكد أن المستخدم يملك صلاحية إنشاء الجداول وأن القاعدة غير تالفة، ثم أعد المحاولة.";
    public const string StartupUnexpected =
        "حدث خطأ غير متوقع أثناء تهيئة التطبيق.\r\nراجع إعدادات الاتصال وملف README، ثم أعد المحاولة.";

    // Shared
    public const string Password = "كلمة المرور";
    public const string CapsLockWarning = "مفتاح الأحرف الكبيرة (Caps Lock) مفعّل";
    public const string ShowPassword = "إظهار كلمة المرور";
    public const string UnexpectedError = "حدث خطأ غير متوقع. حاول مرة أخرى.";
    public const string DatabaseError = "تعذر الاتصال بقاعدة البيانات. تحقق من تشغيل الخادم ثم حاول مرة أخرى.";

    // First run
    public const string SetupTitle = "إعداد أول حساب";
    public const string SetupIntro = "لا يوجد أي حساب بعد. أنشئ حساب الموظف الأول للبدء.";
    public const string ConfirmPassword = "تأكيد كلمة المرور";
    public const string SetupSubmit = "إنشاء الحساب";

    // Login
    public const string LoginTitle = "تسجيل الدخول";
    public const string LoginSubmit = "دخول";

    // Main shell
    public const string UnsavedChanges = "هل تريد حفظ التغييرات قبل المغادرة؟";
    public const string Discard = "تجاهل التغييرات";
    public const string Stay = "البقاء";
    public const string Logout = "تسجيل الخروج";
    public const string Collapse = "طي القائمة";
    public const string Expand = "توسيع القائمة";

    public const string CenterLocation = "مركز الصيانة";
    public const string Workspace = "مساحة العمل";
    public const string Management = "الإدارة";
    public const string Dashboard = "لوحة التحكم";
    public const string Reception = "استقبال جهاز";
    public const string Customers = "العملاء";
    public const string Technicians = "الفنيون";
    public const string Inventory = "المخزون";
    public const string Repairs = "أوامر الصيانة";
    public const string Reports = "التقارير";
    public const string Settings = "الإعدادات";

    // Staff account settings
    public const string PersonalInformation = "المعلومات الشخصية";
    public const string SignInPhone = "رقم هاتف تسجيل الدخول";
    public const string ConfirmSignInPhonePassword = "كلمة المرور الحالية لتغيير رقم الهاتف";
    public const string AccountCreatedAt = "تاريخ إنشاء الحساب";
    public const string ProfileSaved = "تم حفظ المعلومات الشخصية.";
    public const string ProfileUnavailable = "تعذر تحميل بيانات حساب الموظف.";
    public const string ReviewProfileDraft = "راجع المعلومات المحفوظة، ثم أعد تطبيق مسودتك أو تجاهلها.";
    public const string ReapplyProfileDraft = "إعادة تطبيق المسودة";
    public const string ProfilePhoto = "الصورة الشخصية";
    public const string ChooseProfilePhoto = "اختيار صورة";
    public const string ReplaceProfilePhoto = "استبدال الصورة";
    public const string RemoveProfilePhoto = "إزالة الصورة";
    public const string ProfilePhotoFileFilter = "صور JPEG وPNG|*.jpg;*.jpeg;*.png|جميع الملفات|*.*";
    public const string ReadProfilePhotoFailed = "تعذر فتح ملف الصورة. تحقق من صلاحية الوصول إليه.";
    public const string Security = "الأمان";
    public const string ChangePassword = "تغيير كلمة المرور";
    public const string CurrentPassword = "كلمة المرور الحالية";
    public const string NewPassword = "كلمة المرور الجديدة";
    public const string PasswordChanged = "تم تغيير كلمة المرور.";

    // Customers and devices
    public const string Search = "بحث";
    public const string SearchHint = "ابحث بالاسم أو الهاتف أو الرقم التسلسلي";
    public const string Add = "إضافة";
    public const string Edit = "تعديل";
    public const string Delete = "حذف";
    public const string Details = "التفاصيل";
    public const string Save = "حفظ";
    public const string Cancel = "إلغاء";
    public const string Close = "إغلاق";
    public const string Loading = "جارٍ التحميل...";

    public const string CustomersTitle = "العملاء";
    public const string CustomersSubtitle = "البيانات الشخصية ووسائل التواصل";
    public const string CustomerAdd = "إضافة عميل";
    public const string CustomerName = "اسم العميل";
    public const string NoCustomers = "لا يوجد عملاء.";
    public const string CustomerDelete = "حذف العميل";
    public const string NoSearchResults = "لا توجد نتائج مطابقة للبحث.";
    public const string CustomerNew = "عميل جديد";
    public const string CustomerEdit = "تعديل بيانات العميل";
    public const string DeviceDelete = "حذف الجهاز";
    public const string CustomerDeleteConfirm = "هل تريد حذف العميل \"{0}\"؟ لا يمكن التراجع.";
    public const string FullName = "الاسم الكامل";
    public const string Phone = "رقم الهاتف";
    public const string InvalidEmail = "أدخل بريدًا إلكترونيًا صحيحًا.";
    public const string Email = "البريد الإلكتروني";
    public const string Address = "العنوان";
    public const string Notes = "ملاحظات";
    public const string CreatedAt = "تاريخ الإضافة";

    public const string DevicesTitle = "أجهزة العميل";
    public const string RepairHistoryTitle = "سجل الصيانة للجهاز المحدد";
    public const string NoDevices = "لا توجد أجهزة لهذا العميل.";
    public const string NoRepairs = "لا يوجد سجل صيانة لهذا الجهاز.";
    public const string DeviceNew = "جهاز جديد";
    public const string DeviceEdit = "تعديل بيانات الجهاز";
    public const string DeviceDeleteConfirm = "هل تريد حذف الجهاز \"{0}\"؟ لا يمكن التراجع.";
    public const string DeviceTypeLabel = "نوع الجهاز";
    public const string Brand = "الماركة";
    public const string Model = "الموديل";
    public const string SerialNumber = "الرقم التسلسلي";
    public const string RepairNumber = "رقم الإصلاح";
    public const string Status = "الحالة";
    public const string ReportedIssue = "المشكلة المبلّغ عنها";
    public const string ReceivedAt = "تاريخ الاستلام";
    public const string RepairsCount = "عدد الإصلاحات";

    // Technicians
    public const string TechniciansSubtitle = "متابعة فريق الصيانة وتوزيع أوامر العمل";
    public const string TechnicianTeam = "فريق الصيانة";
    public const string TechnicianName = "اسم الفني";
    public const string TechnicianCount = "عدد الفنيين";
    public const string RegisteredTechnicians = "فني مسجّل";
    public const string AssignedToTechnicians = "مسندة إلى الفنيين";
    public const string TechnicianCompletions = "الإصلاحات المكتملة";
    public const string TechnicianCompletionPeriod = "هذا الشهر";
    public const string TechnicianMonthlyCompletions = "مكتملة هذا الشهر";
    public const string TechnicianActiveColumn = "نشطة";
    public const string TechnicianActiveOrders = "أوامر";
    public const string TechnicianDetails = "تفاصيل الفني";
    public const string BackToTechnicians = "العودة إلى الفنيين";
    public const string TechnicianWorkInProgress = "قيد العمل";
    public const string TechnicianAwaitingCustomer = "بانتظار قرار العميل";
    public const string TechnicianMonthlyPerformance = "الأداء خلال الشهر";
    public const string TechnicianWeeklyCompletions = "الإصلاحات المكتملة أسبوعياً";
    public const string TechnicianWeek = "الأسبوع {0}";
    public const string TechnicianAssignedOrders = "أحدث الأوامر المسندة";
    public const string TechnicianNoAssignedOrders = "لا توجد أوامر صيانة مسندة لهذا الفني.";
    public const string TechniciansTitle = "الفنيون";
    public const string TechnicianSearchHint = "ابحث بالاسم أو الهاتف أو التخصص";
    public const string NoTechnicians = "لا يوجد فنيون بعد.";
    public const string TechnicianNew = "إضافة فني";
    public const string TechnicianEdit = "تعديل بيانات الفني";
    public const string TechnicianDeleteConfirm = "هل تريد حذف الفني \"{0}\"؟ لا يمكن التراجع.";
    public const string Specialization = "التخصص";
    public const string ActiveCount = "الجارية";
    public const string DeleteTechnicianTitle = "حذف الفني";
    public const string ClearSearch = "مسح البحث";
    public const string FieldRequired = "هذا الحقل مطلوب.";
    public static string NoMatchingResults(string term) => $"لا نتائج مطابقة لـ «{term}»";

    // Repairs
    public const string RepairsTitle = "أوامر الصيانة";
    public const string RepairListNumber = "رقم الأمر";
    public const string RepairInProgressFilter = "قيد الصيانة";
    public const string RepairSearchHint = "ابحث برقم الإصلاح أو العميل أو الهاتف أو الجهاز أو المشكلة";
    public const string ActiveFilter = "النشطة";
    public const string AllFilter = "الكل";
    public const string ClearFilter = "مسح التصفية";
    public const string NoRepairsYet = "لا توجد أوامر إصلاح. استلم أول جهاز من زر \"استلام جهاز\".";
    public const string ReceiveDevice = Reception;
    public const string ReceiveTitle = "استقبال جهاز جديد";
    public const string ReceiveSubtitle = "تسجيل بيانات العميل والجهاز وفتح أمر صيانة";
    public const string ReceiveCustomerDetails = "بيانات العميل";
    public const string ReceiveDeviceDetails = "بيانات الجهاز";
    public const string ReceiveDeviceSearch = "ابحث بالنوع أو الشركة أو الموديل أو الرقم التسلسلي";
    public const string ReceiveIssueHint = "اكتب المشكلة التي أبلغ عنها العميل...";
    public const string ReceiveSubmit = "إنشاء أمر صيانة";
    public const string ReceiveSucceeded = "تم إنشاء أمر الصيانة.";
    public const string OpenRepair = "فتح";
    public const string Customer = "العميل";
    public const string Device = "الجهاز";
    public const string Technician = "الفني";
    public const string ReceiveForRepair = Reception;
    public const string PickCustomerAndDevice = "اختر العميل والجهاز أولًا.";
    public const string NoTechnicianAssigned = "غير معيّن";
    public const string RepairOrderHeading = "أمر الصيانة";
    public const string RepairDetailsTitle = "تفاصيل أمر الصيانة";
    public const string HistoryTab = "السجل";
    public const string Change = "تغيير";
    public const string AssignFirst = "عيّن فنياً أولاً";
    public const string Unsaved = "غير محفوظ";
    public const string RepairCancelled = "تم إلغاء الإصلاح.";
    public const string ApprovalPrompt = "هل وافق العميل على التقدير البالغ {0}؟";
    public const string NoApprovals = "لم تُسجّل موافقات بعد.";
    public const string PartsTab = "القطع والتكلفة";
    public static readonly string[] RepairSteps = ["تم الاستلام", "قيد التشخيص", "بانتظار الموافقة", "قيد الصيانة", "مكتمل", "تم التسليم"];
    public static string RepairStepStatus(RepairStepState state) => state switch
    {
        RepairStepState.Done => "تمت المرحلة",
        RepairStepState.Current => "المرحلة الحالية",
        RepairStepState.Cancelled => "أُلغيت في هذه المرحلة",
        _ => "مرحلة لاحقة",
    };
    public const string Diagnosis = "التشخيص";
    public const string EstimatedCost = "التكلفة التقديرية (د.ل)";
    public const string AssignTechnician = "تعيين الفني";
    public const string StartDiagnosis = "بدء التشخيص";
    public const string SaveDiagnosis = "حفظ التشخيص";
    public const string SendForApproval = "إرسال للموافقة";
    public const string ApproveEstimate = "تسجيل الموافقة";
    public const string ReviseEstimate = "تعديل التقدير";
    public const string CancelRepair = "إلغاء الإصلاح";
    public const string ApprovedAmount = "المبلغ المعتمد (د.ل)";
    public const string ApprovalNote = "ملاحظة الموافقة (اختياري)";
    public const string ReviseReasonTitle = "سبب إعادة الأمر للتشخيص";
    public const string CancelReasonTitle = "سبب إلغاء أمر الإصلاح";
    public const string CancelRepairConfirm = "هل تريد إلغاء أمر الإصلاح؟ لا يمكن التراجع.";
    public const string TrackRepairStatus = "تتبع حالة الطلب";
    public const string StatusHistoryTitle = "سجل النشاط";
    public const string ApprovalsTitle = "الموافقات";
    public const string ChangedAt = "التاريخ";
    public const string RepairStatusColumn = "حالة الطلب";
    public const string ChangedTime = "الوقت";
    public const string Note = "ملاحظة";
    public const string ByStaff = "بواسطة";
    public const string Amount = "المبلغ";
    public const string CancelledReason = "سبب الإلغاء";

    // Parts, labor and completion
    public const string UsedPartsTitle = "القطع المستخدمة";
    public const string Consumed = "المستهلك";
    public const string Returned = "المُرجَع";
    public const string NetQuantity = "الصافي";
    public const string UnitPrice = "سعر الوحدة (د.ل)";
    public const string LineTotal = "الإجمالي (د.ل)";
    public const string NoPartsUsed = "لم تُستخدم قطع بعد.";
    public const string AddPart = "إضافة قطعة";
    public const string ReturnPart = "إرجاع قطعة";
    public const string AddPartTitle = "استهلاك قطعة من المخزون";
    public const string ReturnPartTitle = "إرجاع قطعة إلى المخزون";
    public const string PickPart = "القطعة";
    public const string PickPartFirst = "اختر قطعة أولًا.";
    public const string SearchParts = "بحث بالاسم أو الرمز";
    public const string NoMatchingParts = "لا توجد قطع مطابقة.";
    public const string PartChoice = "{0} ({1}) · المتوفر {2}";
    public const string InvalidPartQuantity = "أدخل عددًا صحيحًا بين 1 و{0}.";
    public const string CancelWithReturnsConfirm = "سيُلغى أمر الإصلاح. القطع المستهلكة التي لا تُرجَع تبقى مستهلكة.";
    public const string NoPartsInStock = "لا توجد قطع متوفرة في المخزون.";
    public const string ReturnableQuantity = "الأقصى القابل للإرجاع";
    public const string LaborCost = "أجور العمل (د.ل)";
    public const string SaveLabor = "حفظ العمالة";
    public const string CompleteRepair = "إكمال الإصلاح";
    public const string ReopenRepair = "إعادة فتح";
    public const string ReopenReasonTitle = "سبب إعادة فتح أمر الإصلاح";
    public const string ReopenConfirm = "هل تريد إعادة الأمر إلى قيد الإصلاح؟ يُمسح تاريخ الإكمال.";
    public const string PartsTotal = "تكلفة القطع";
    public const string LaborSummary = "أجور العمل";
    public const string PreDiscountTotal = "الإجمالي قبل الخصم";
    public const string LatestApproved = "آخر مبلغ موافق عليه";
    public const string CancelWithReturnsTitle = "إلغاء أمر الإصلاح وإرجاع القطع";
    public const string ReturnQuantityColumn = "الكمية المُرجعة";
    public const string CancelReturnsHint = "حدّد الكمية المُرجعة فعليًا إلى المخزون لكل قطعة. ما لا يُرجَع يبقى مستهلكًا ولا يُفوتَر.";
    public const string ReturnQuantityInvalid = "كمية الإرجاع يجب أن تكون عددًا صحيحًا بين 0 والكمية القابلة للإرجاع.";

    // Billing and delivery
    public const string InvoiceNumber = "رقم الفاتورة";
    public const string Subtotal = "المجموع الفرعي";
    public const string Discount = "الخصم (د.ل)";
    public const string InvoiceTotal = "إجمالي الفاتورة";
    public const string PaidAmount = "المدفوع";
    public const string OutstandingAmount = "المتبقي";
    public const string PaymentAmount = "مبلغ الدفعة (د.ل)";
    public const string RecordPayment = "تسجيل دفعة";
    public const string CreateInvoice = "إنشاء الفاتورة";
    public const string DeliverDevice = "تسليم الجهاز";
    public const string CreateInvoiceConfirm = "إصدار الفاتورة نهائي: تُثبَّت الأسعار والخصم ولا يمكن تعديلها أو إعادة فتح الأمر. هل تريد المتابعة؟";
    public const string BillingTab = "الفاتورة والدفع";
    public const string InvoiceLinesTitle = "بنود الفاتورة";
    public const string PaymentsTitle = "الدفعات";
    public const string InvoicePreviewTitle = "معاينة الفاتورة";
    public const string LaborLine = "أجور العمل";
    public const string NoPaymentsYet = "لا توجد دفعات بعد.";
    public const string RecordReapproval = "تسجيل موافقة جديدة";
    public const string ReapprovalTitle = "موافقة جديدة من العميل";
    public const string ReapprovalTotalLabel = "الإجمالي المطلوب الموافقة عليه";
    public const string ReapprovalNeeded = "الإجمالي بعد الخصم يتجاوز آخر مبلغ موافق عليه ({0}). سجّل موافقة جديدة قبل إنشاء الفاتورة.";
    public const string InvalidPaymentAmount = "أدخل مبلغ دفعة أكبر من صفر، بثلاث منازل عشرية على الأكثر.";
    public const string DeliverBlocked = "يجب سداد المتبقي قبل التسليم";
    public const string DiscountTooHigh = "الخصم لا يمكن أن يتجاوز الإجمالي قبل الخصم.";
    public const string InvoiceCreated = "تم إنشاء الفاتورة.";
    public const string PaymentRecorded = "تم تسجيل الدفعة.";
    public const string ReapprovalRecorded = "تم تسجيل الموافقة الجديدة.";
    public const string DeviceDelivered = "تم تسليم الجهاز.";
    public const string DeliverConfirm = "هل تريد تسليم الجهاز للعميل؟ بعد التسليم لا يمكن تعديل الأمر.";

    public static string PaymentStatusName(InvoicePaymentStatus status) => status switch
    {
        InvoicePaymentStatus.Unpaid => "غير مدفوعة",
        InvoicePaymentStatus.PartiallyPaid => "مدفوعة جزئيًا",
        _ => "مدفوعة بالكامل",
    };

    // Dashboard and reports
    public const string DashboardTitle = "لوحة المعلومات";
    public const string Refresh = "تحديث";
    public const string ActiveRepairsCard = "الأوامر النشطة";
    public static string DashboardGreeting(string name) => $"أهلاً، {name}";
    public const string ActiveRepairsCaption = "داخل مركز الصيانة";
    public const string AwaitingApprovalCaption = "تحتاج متابعة العميل";
    public const string InProgressCaption = "لدى الفنيين";
    public const string ReadyForDeliveryCard = "جاهزة للتسليم";
    public const string ReadyForDeliveryCaption = "اكتملت الصيانة";
    public const string DeliveredDevices = "الأجهزة المسلّمة";
    public const string DeliveredDevicesScope = "جميع الفنيين على مستوى المركز";
    public const string DeliveredLastSevenDays = "آخر 7 أيام";
    public const string DeliveredThisYear = "هذا العام";
    public const string DeliveredPeriodCaption = "جهاز تم تسليمه خلال الفترة";
    public const string LatestRepairOrders = "أحدث أوامر الصيانة";
    public const string ViewAllOrders = "عرض الكل";
    public const string NoLatestOrders = "لا توجد أوامر صيانة بعد.";
    public const string Count = "العدد";
    public const string Revenue = "الإيراد";

    public const string ReportsTitle = "التقارير";
    public const string ReportsSubtitle = "التقارير المالية والتشغيلية وتقارير المخزون";
    public const string ReportFinancial = "التقارير المالية";
    public const string ReportOperational = "التقارير التشغيلية";
    public const string ReportInventory = "تقارير المخزون";
    public const string DateFrom = "من تاريخ";
    public const string DateTo = "إلى تاريخ";
    public const string Grouping = "التجميع";
    public const string GroupByDay = "يومي";
    public const string GroupByMonth = "شهري";
    public const string RunReport = "عرض التقرير";
    public const string ReportNoRows = "لا توجد بيانات لهذه الخيارات.";
    public const string ReportNoInvoice = "لا توجد فاتورة لهذا الأمر.";
    public const string ReportInvalidRange = "تاريخ النهاية لا يمكن أن يسبق تاريخ البداية.";
    public const string ReportPreviewFailed = "تعذر إعداد معاينة التقرير. اضغط «طباعة» للمحاولة مرة أخرى.";
    public const string ReportPrint = "طباعة";
    public const string PrintInvoice = "طباعة الفاتورة";
    public const string ReportPrintFailed = "تعذرت طباعة التقرير. تحقق من الطابعة ثم حاول مرة أخرى.";
    public const string ReportExportPdf = "حفظ بصيغة PDF";
    public const string PdfDocument = "مستند PDF";
    public const string PdfFileFilter = PdfDocument + " (*.pdf)|*.pdf";
    public const string ReportExportFailed = "تعذر حفظ التقرير بصيغة PDF. حاول مرة أخرى.";

    public const string ReportRepairInvoice = "فاتورة الصيانة";
    public const string ReportCustomerActivity = "حركة الزبائن";
    public const string CustomerActivitySubtitle = "ابحث عن الزبون لعرض فواتيره وطباعتها";
    public const string CustomerActivitySearch = "ابحث باسم الزبون...";
    public const string CustomerActivityNoMatches = "لم يتم العثور على زبون.";
    public const string CustomerActivityNoInvoices = "لا توجد فواتير لهذا الزبون حتى الآن.";
    public const string CustomerActivityChangeCustomer = "تغيير الزبون";
    public const string CustomerActivityPickMatch = "اختر زبوناً لعرض فواتيره.";
    public const string CustomerActivityInvoiceCount = "عدد الفواتير";
    public const string CustomerActivityInvoiceCountCaption = "فاتورة مستقلة";
    public const string CustomerActivityPaidCaption = "إجمالي الدفعات";
    public const string CustomerActivityOutstandingCaption = "المستحق على الزبون";
    public const string CustomerActivityDevice = "الجهاز الذي تمت صيانته";
    public const string CustomerActivityTechnician = "الفني المسؤول";
    public const string CustomerActivitySelectAll = "تحديد الكل";
    public const string CustomerActivitySelectInvoice = "تحديد الفاتورة {0}";
    public const string CustomerActivitySelectionCount = "تم تحديد {0} من {1}";
    public const string CustomerActivityPrintSelected = "طباعة المحدد";
    public const string CustomerActivityPrintAll = "طباعة الكل";
    public const string CustomerActivityExportSelected = "تصدير المحدد PDF";
    public const string CustomerActivityExportAll = "تصدير الكل PDF";
    public const string CustomerActivityPreviewFailed = "تعذر إعداد معاينة الفواتير. حاول مرة أخرى.";
    public const string ReportRevenue = "الإيرادات حسب الفترة";
    public const string ReportRevenueTotal = "إجمالي الإيرادات المحصّلة";
    public const string ReportCollectedAmount = "المبلغ المحصّل";
    public const string ReportTechnicians = "أداء الفنيين";
    public const string ReportMostUsedParts = "القطع الأكثر استخداماً";
    public const string ReportLowStock = "المخزون المنخفض";
    public const string ReportStockItem = "الصنف";
    public const string ReportUsedQuantity = "الكمية المستخدمة";
    public const string ReportUsedPartsValue = "قيمة القطع";
    public const string ReportUsedPartsTotal = "إجمالي القطع المستخدمة";
    public const string ReportAvailableQuantity = "المتاح";
    public const string ReportStockReviewTotal = "أصناف تحتاج مراجعة";
    public const string ReportOutstanding = "الفواتير المستحقة";
    public const string ReportOutstandingTotal = "إجمالي المستحقات";

    public const string Period = "الفترة";
    public const string PaymentsCount = "عدد الدفعات";
    public const string Total = "الإجمالي";
    public const string ReportActiveOrders = "الأوامر النشطة";
    public const string CompletedCount = "المكتملة";
    public const string DeliveredCount = "المسلّمة";
    public const string NetUsed = "صافي المستخدم";
    public const string Description = "البند";
    public const string ReceivedOn = "تاريخ الاستلام";
    public const string CompletedOn = "تاريخ الاكتمال";
    public const string DeliveredOn = "تاريخ التسليم";
    public const string InvoiceNumberLabel = "رقم الفاتورة";
    public const string InvoiceTotalLabel = "إجمالي الفاتورة";
    public const string IssuedOn = "تاريخ الإصدار";
    public const string PaidLabel = "المدفوع";
    public const string RemainingLabel = "المتبقي";
    public const string LaborLabel = "أجرة العمل";
    public const string PartsLabel = "القطع";
    public const string SubtotalLabel = "المجموع الفرعي";
    public const string DiscountLabel = "الخصم";
    public const string TotalLabel = "الإجمالي";
    public const string PaymentLabel = "دفعة";

    // Inventory
    public const string InventoryTitle = "المخزون";
    public const string InventorySearchHint = "ابحث بالاسم أو رمز SKU أو الفئة";
    public const string NoSpareParts = "لا توجد قطع في المخزون بعد.";
    public const string InventorySubtitle = "إدارة قطع الغيار ومراقبة الكميات المتاحة";
    public const string InventoryAdd = "إضافة صنف";
    public const string InventoryPartCount = "إجمالي الأصناف";
    public const string InventoryRegisteredParts = "صنف مسجّل";
    public const string InventoryPurchaseValue = "قيمة المخزون";
    public const string InventoryAtPurchasePrice = "حسب سعر الشراء";
    public const string InventoryLowStock = "مخزون منخفض";
    public const string InventoryNeedsRestock = "تحتاج إعادة توريد";
    public const string InventoryOutOfStock = "أصناف نافدة";
    public const string InventoryUnavailable = "غير متاحة للصيانة";
    public const string InventoryOutFilter = "نافد";
    public const string InventoryOutBadge = "نفد المخزون";
    public const string InventoryPartColumn = "الصنف";
    public const string InventoryPurchaseColumn = "الشراء";
    public const string InventorySellingColumn = "البيع";
    public const string InventoryResultCount = "عرض {0} من {1} أصناف";
    public const string BackToInventory = "العودة إلى المخزون";
    public const string NoInventoryFilterMatches = "لا توجد أصناف بهذه الحالة.";
    public const string OpenPart = "فتح";
    public const string DeletePart = "حذف القطعة";
    public const string StockOut = "نفد";
    public const string InvalidPrice = "أدخل مبلغًا غير سالب بأقصى حد 999999999.999 وبثلاث منازل عشرية على الأكثر.";
    public const string InvalidQuantity = "أدخل عددًا صحيحًا بين 0 و{0}.";
    public const string SparePartNew = "قطعة جديدة";
    public const string SparePartEdit = "تعديل بيانات القطعة";
    public const string SparePartDeleteConfirm = "هل تريد حذف القطعة \"{0}\"؟ لا يمكن التراجع.";
    public const string PartName = "اسم القطعة";
    public const string Sku = "رمز SKU";
    public const string Category = "الفئة";
    public const string PurchasePrice = "سعر الشراء (د.ل)";
    public const string SellingPrice = "سعر البيع (د.ل)";
    public const string Quantity = "الكمية";
    public const string MinStock = "الحد الأدنى";
    public const string OpeningQuantity = "الكمية الافتتاحية";
    public const string StockStatus = "الحالة";
    public const string StockLow = "منخفض";
    public const string StockOk = "متوفر";
    public const string StockIn = "توريد كمية";
    public const string StockReceived = "تم تحديث رصيد المخزون.";
    public const string InvalidStockIn = "أدخل عددًا صحيحًا موجبًا لا يتجاوز {0}.";
    public const string Movements = "الحركات";
    public const string StockInTitle = "توريد كمية جديدة";
    public const string CurrentQuantity = "الكمية الحالية";
    public const string QuantityToAdd = "الكمية المضافة";
    public const string Reason = "السبب";
    public const string ReasonOptional = "السبب (اختياري)";
    public const string MovementsTitle = "سجل حركات المخزون";
    public const string MovementType = "نوع الحركة";
    public const string MovementBy = "الموظف";
    public const string MovementDate = "التاريخ";
    public const string MovementTime = "الوقت";
    public const string MovementReference = "المرجع";
    public const string NoMovements = "لا توجد حركات لهذه القطعة.";
    public const string OpeningQuantityNote = "تُسجّل الكمية الافتتاحية كحركة توريد.";
    public const string QuantityNote = "لإضافة مخزون، استخدم زر توريد كمية.";
    public const string PartAvailableQuantity = "الكمية المتاحة";
    public const string PartStockUnits = "قطعة في المخزون";
    public const string PartReorderThreshold = "حد إعادة الطلب";
    public const string PartPerUnit = "للقطعة الواحدة (د.ل)";
    public const string PartUnitPurchasePrice = "سعر الشراء";
    public const string PartUnitSellingPrice = "سعر البيع";
    public const string PartFinancialValue = "القيمة المالية";
    public const string PartPurchaseValue = "القيمة بسعر الشراء";
    public const string PartPotentialSellingValue = "قيمة البيع المتوقعة";
    public const string PartUnitPriceDifference = "فرق السعر للقطعة";
    public const string PartMovementCount = "عدد الحركات: {0}";

    public static string MovementTypeName(StockMovementType type) => type switch
    {
        StockMovementType.StockIn => "توريد",
        StockMovementType.RepairConsumption => "صرف للصيانة",
        StockMovementType.Return => "مرتجع",
        _ => "تسوية",
    };

    public static string DeviceTypeName(DeviceType type) => type switch
    {
        DeviceType.Desktop => "حاسوب مكتبي",
        DeviceType.Laptop => "حاسوب محمول",
        DeviceType.Monitor => "شاشة",
        DeviceType.Printer => "طابعة",
        _ => "أخرى",
    };

    public static string RepairStatusName(RepairStatus status) => status switch
    {
        RepairStatus.Received => "تم الاستلام",
        RepairStatus.Diagnosing => "قيد التشخيص",
        RepairStatus.AwaitingApproval => "بانتظار الموافقة",
        RepairStatus.InProgress => "قيد الإصلاح",
        RepairStatus.Completed => "مكتمل",
        RepairStatus.Delivered => "تم التسليم",
        _ => "ملغى",
    };
}
