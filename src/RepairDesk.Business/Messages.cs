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
}
