using RepairDesk.Presentation.Controls;

namespace RepairDesk.Tests.Unit;

public class ReportNavigationTests
{
    [Fact]
    public void StaffSeeSixReportsInV4GroupOrder()
    {
        Assert.Equal(
            ["التقارير المالية", "التقارير التشغيلية", "تقارير المخزون"],
            ReportsPage.Navigation.Select(group => group.Title));
        Assert.Collection(ReportsPage.Navigation.Select(group => group.Entries.Select(entry => entry.Title)),
            financial => Assert.Equal(["الإيرادات حسب الفترة", "الفواتير المستحقة", "فاتورة الصيانة"], financial),
            operational => Assert.Equal(["أداء الفنيين"], operational),
            inventory => Assert.Equal(["القطع الأكثر استخداماً", "المخزون المنخفض"], inventory));
    }
}
