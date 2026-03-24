namespace StudentPortal.Diagnostics.Services;

public class EnvironmentReportService : IEnvironmentReportService
{
    public string GetReport(IWebHostEnvironment env)
    {
        return $"Environment: {env.EnvironmentName}\nApp: {env.ApplicationName}";
    }
}