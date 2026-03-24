namespace StudentPortal.Diagnostics.Services;

public interface IEnvironmentReportService
{
    string GetReport(IWebHostEnvironment env);
}