# Use RDLC for printable reports

The instructor approved RDLC for RepairDesk. Use the community port `ReportViewerCore.WinForms` 15.1.34 in Presentation. The port runs on the application's .NET 10 Windows target. Microsoft's ReportViewer control targets .NET Framework and would require changing the application's runtime.

The viewer is created in code because the WinForms designer does not support this port. The renderer and preview share the same embedded RDLC and binding. Business report queries continue to return DTOs without depending on the reporting engine. The engine compiles expressions at runtime without a sandbox, so load only definitions embedded in the Presentation assembly. Use the standard, untrimmed deployment with separate assemblies.

Column headings are positioned by hand in the page header because the renderer skips repeated RTL tablix headers, so any column width change must be mirrored in the page header.

Microsoft does not support the community port. NuGet lists the package as MIT, but the port's author cautions that redistribution of the decompiled and modified Microsoft code is most likely not legal. This risk is accepted for the university project. Communicate the caveat to the instructor before redistributing the application.
