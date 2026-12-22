using Microsoft.Reporting.WinForms;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Reporting;

internal sealed class ArabicReportViewerMessages : IReportViewerMessages4
{
    public string DocumentMapButtonToolTip => "خريطة التقرير";
    public string ParameterAreaButtonToolTip => "خيارات التقرير";
    public string FirstPageButtonToolTip => "الصفحة الأولى";
    public string PreviousPageButtonToolTip => "الصفحة السابقة";
    public string CurrentPageTextBoxToolTip => "رقم الصفحة الحالية";
    public string PageOf => "من";
    public string NextPageButtonToolTip => "الصفحة التالية";
    public string LastPageButtonToolTip => "الصفحة الأخيرة";
    public string BackButtonToolTip => "رجوع";
    public string RefreshButtonToolTip => "تحديث التقرير";
    public string PrintButtonToolTip => Strings.ReportPrint;
    public string ExportButtonToolTip => "تصدير";
    public string ZoomControlToolTip => "التكبير";
    public string SearchTextBoxToolTip => "النص المراد البحث عنه";
    public string FindButtonToolTip => "بحث";
    public string FindNextButtonToolTip => "النتيجة التالية";
    public string FoundResultText => "تم العثور على النص.";
    public string ZoomToPageWidth => "عرض الصفحة";
    public string ZoomToWholePage => "الصفحة كاملة";
    public string FindButtonText => FindButtonToolTip;
    public string FindNextButtonText => "التالي";
    public string ViewReportButtonText => Strings.RunReport;
    public string ProgressText => Strings.Loading;
    public string TextNotFound => "لم يتم العثور على النص.";
    public string NoMoreMatches => "لا توجد نتائج أخرى.";
    public string ChangeCredentialsText => "تغيير بيانات الدخول";
    public string NullCheckBoxText => "بلا قيمة";
    public string NullValueText => NullCheckBoxText;
    public string TrueValueText => "نعم";
    public string FalseValueText => "لا";
    public string SelectAValue => "اختر قيمة";
    public string UserNamePrompt => "اسم المستخدم";
    public string PasswordPrompt => "كلمة المرور";
    public string SelectAll => "تحديد الكل";
    public string PrintLayoutButtonToolTip => "تخطيط الطباعة";
    public string PageSetupButtonToolTip => "إعداد الصفحة";
    public string NullCheckBoxToolTip => "استخدام قيمة فارغة";
    public string TotalPagesToolTip => "إجمالي الصفحات";
    public string StopButtonToolTip => "إيقاف";
    public string DocumentMapMenuItemText => DocumentMapButtonToolTip;
    public string BackMenuItemText => BackButtonToolTip;
    public string RefreshMenuItemText => RefreshButtonToolTip;
    public string PrintMenuItemText => PrintButtonToolTip;
    public string PrintLayoutMenuItemText => PrintLayoutButtonToolTip;
    public string PageSetupMenuItemText => PageSetupButtonToolTip;
    public string ExportMenuItemText => ExportButtonToolTip;
    public string StopMenuItemText => StopButtonToolTip;
    public string ZoomMenuItemText => ZoomControlToolTip;
    public string ViewReportButtonToolTip => ViewReportButtonText;
    public string ExportErrorTitle => "خطأ في التصدير";
    public string AllFilesFilter => "كل الملفات (*.*)|*.*";
    public string PromptAreaErrorTitle => "خطأ في خيارات التقرير";
    public string StringToolTip => "أدخل نصاً";
    public string FloatToolTip => "أدخل رقماً";
    public string IntToolTip => "أدخل عدداً صحيحاً";
    public string DateToolTip => "أدخل تاريخاً";
    public string MessageBoxTitle => Strings.AppTitle;
    public string ProcessingStopped => "توقف إعداد التقرير.";
    public string HyperlinkErrorTitle => "تعذر فتح الرابط";
    public string CancelLinkText => Strings.Cancel;
    public string ExportDialogTitle => ExportButtonToolTip;
    public string ExportDialogCancelButton => Strings.Cancel;
    public string ExportDialogStatusText => "جارٍ تصدير التقرير...";
    public string FalseBooleanToolTip => FalseValueText;
    public string TrueBooleanToolTip => TrueValueText;
    public string ShowDocumentMapButtonTooltip => "إظهار خريطة التقرير";
    public string HideDocumentMapButtonTooltip => "إخفاء خريطة التقرير";
    public string ShowParameterAreaButtonToolTip => "إظهار خيارات التقرير";
    public string HideParameterAreaButtonToolTip => "إخفاء خيارات التقرير";

    public string GetLocalizedNameForRenderingExtension(string format) =>
        format == "PDF" ? Strings.PdfDocument : format;

    public string ParameterMissingSelectionError(string parameterPrompt) => $"اختر قيمة لـ «{parameterPrompt}».";
    public string ParameterMissingValueError(string parameterPrompt) => $"أدخل قيمة لـ «{parameterPrompt}».";
    public string CredentialMissingUserNameError(string dataSourcePrompt) => $"أدخل اسم المستخدم لـ «{dataSourcePrompt}».";
    public string TotalPages(int pageCount, PageCountMode pageCountMode) =>
        pageCountMode == PageCountMode.Estimate ? $"{pageCount} على الأقل" : $"{pageCount}";
}
