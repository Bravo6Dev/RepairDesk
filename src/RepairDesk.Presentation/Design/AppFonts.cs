using System.Drawing.Text;
using System.Runtime.InteropServices;
using RepairDesk.Presentation.Infrastructure;

namespace RepairDesk.Presentation.Design;

internal static class AppFonts
{
    private const uint FrPrivate = 0x10;

    // Both registrations must live as long as the UI. Windows drops private fonts on process exit.
    private static readonly PrivateFontCollection Collection = new();

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern int AddFontResourceEx(string file, uint flags, IntPtr reserved);

    public static (FontFamily Regular, FontFamily Bold, FontFamily ExtraBold)? Load()
    {
        try
        {
            foreach (var weight in new[] { "Light", "Regular", "Bold", "ExtraBold" })
            {
                var path = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts", $"Almarai-{weight}.ttf");
                if (AddFontResourceEx(path, FrPrivate, IntPtr.Zero) == 0)
                {
                    throw new InvalidDataException("GDI could not register the font.");
                }

                Collection.AddFontFile(path);
            }

            // The bundled files expose each weight as a separate GDI family with style Regular.
            var families = Collection.Families.ToDictionary(f => f.Name);
            return (families["Almarai"], families["Almarai Bold"], families["Almarai ExtraBold"]);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            FailureLog.Write("Almarai registration failed, using Segoe UI", ex);
            return null;
        }
    }
}
