using StudentPortal.Diagnostics.Middleware;
using StudentPortal.Diagnostics.Services;

var builder = WebApplication.CreateBuilder(args);

// Регистрация собственных сервисов
builder.Services.AddStudentPortalServices();

// Сохраняем ссылку на коллекцию сервисов для использования позже
var serviceCollection = builder.Services;

var app = builder.Build();

// 1. ErrorHandlingMiddleware (должен быть первым)
app.UseMiddleware<ErrorHandlingMiddleware>();

// 2. Inline middleware с замером времени
app.Use(async (context, next) =>
{
    var start = DateTime.Now;
    Console.WriteLine($"[START] {context.Request.Path} at {start:HH:mm:ss.fff}");

    await next();

    var duration = DateTime.Now - start;
    Console.WriteLine($"[END] {context.Request.Path} took {duration.TotalMilliseconds} ms");
});

// 3. UseWhen — ветка для trace=true
app.UseWhen(context => context.Request.Query.ContainsKey("trace") && context.Request.Query["trace"] == "true", appBranch =>
{
    appBranch.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Debug-Trace", "true");
        Console.WriteLine($"[TRACE] Request: {context.Request.Path}");
        await next();
    });
});

// 4. MapWhen — ветка для format=plain (терминальная)
app.MapWhen(context => context.Request.Query.ContainsKey("format") && context.Request.Query["format"] == "plain", appBranch =>
{
    appBranch.Run(async context =>
    {
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync("This is a plain-text response from MapWhen branch.");
    });
});

// 5. Map для /tools с вложенными маршрутами
app.Map("/tools", toolsApp =>
{
    toolsApp.Map("/time", timeApp =>
    {
        timeApp.Run(async context =>
        {
            var dateTimeService = context.RequestServices.GetRequiredService<IDateTimeService>();
            await context.Response.WriteAsync($"Current time: {dateTimeService.GetTime()}");
        });
    });

    toolsApp.Map("/date", dateApp =>
    {
        dateApp.Run(async context =>
        {
            var dateTimeService = context.RequestServices.GetRequiredService<IDateTimeService>();
            await context.Response.WriteAsync($"Current date: {dateTimeService.GetDate()}");
        });
    });

    toolsApp.Map("/info", infoApp =>
    {
        infoApp.Run(async context =>
        {
            var env = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
            await context.Response.WriteAsync($"App: {env.ApplicationName}\nEnv: {env.EnvironmentName}");
        });
    });
});

// 6. Map для /secure с токен-проверкой
app.Map("/secure", secureApp =>
{
    secureApp.UseToken("study2026");

    secureApp.Map("/report", reportApp =>
    {
        reportApp.Run(async context =>
        {
            await context.Response.WriteAsync("Secure report: All systems operational.");
        });
    });
});

// 7. Терминальный обработчик корневого маршрута
app.MapGet("/", async context =>
{
    context.Response.ContentType = "text/html";
    await context.Response.WriteAsync(@"
        <!DOCTYPE html>
        <html>
        <head>
            <title>StudentPortal.Diagnostics</title>
            <style>
                body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
                h1 { color: #333; }
                h2 { color: #555; margin-top: 20px; }
                ul { list-style-type: none; padding: 0; }
                li { margin: 10px 0; }
                a { color: #0066cc; text-decoration: none; }
                a:hover { text-decoration: underline; }
                .container { max-width: 800px; margin: 0 auto; }
                .test-section { background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin-top: 20px; }
                code { background-color: #eef; padding: 2px 4px; border-radius: 3px; font-family: monospace; }
            </style>
        </head>
        <body>
            <div class='container'>
                <h1>StudentPortal.Diagnostics</h1>
                <p>Diagnostic service for student portal. This service demonstrates middleware pipeline concepts.</p>
                
                <h2>Available endpoints:</h2>
                <ul>
                    <li><a href=""/tools/time"">/tools/time</a> - Get current time</li>
                    <li><a href=""/tools/time?trace=true"">/tools/time?trace=true</a> - Get time with trace header (UseWhen demo)</li>
                    <li><a href=""/tools/date"">/tools/date</a> - Get current date</li>
                    <li><a href=""/tools/info"">/tools/info</a> - Get application info</li>
                    <li><a href=""/secure/report"">/secure/report</a> - Secure report (requires token)</li>
                    <li><a href=""/secure/report?token=study2026"">/secure/report?token=study2026</a> - Secure report with valid token</li>
                    <li><a href=""/env"">/env</a> - Environment information</li>
                    <li><a href=""/di/services"">/di/services</a> - Registered services</li>
                </ul>
                
                <div class='test-section'>
                    <h2>Test parameters:</h2>
                    <ul>
                        <li><strong><code>?format=plain</code></strong> - Returns plain text response (MapWhen demo)</li>
                        <li><strong><code>?trace=true</code></strong> - Adds X-Debug-Trace header (UseWhen demo)</li>
                    </ul>
                </div>
            </div>
        </body>
        </html>
    ");
});

// 8. Endpoint для окружения
app.MapGet("/env", async context =>
{
    var env = context.RequestServices.GetRequiredService<IWebHostEnvironment>();
    await context.Response.WriteAsJsonAsync(new
    {
        EnvironmentName = env.EnvironmentName,
        ApplicationName = env.ApplicationName,
        ContentRootPath = env.ContentRootPath,
        WebRootPath = env.WebRootPath
    });
});

// 9. Endpoint для DI (исправленная версия без спецсимволов)
app.MapGet("/di/services", async context =>
{
    context.Response.ContentType = "text/html";
    await context.Response.WriteAsync("<!DOCTYPE html><html><head><title>DI Services - StudentPortal.Diagnostics</title>");
    await context.Response.WriteAsync(@"
        <style>
            body { font-family: 'Segoe UI', Arial, sans-serif; margin: 20px; background-color: #f0f0f0; }
            .container { max-width: 1200px; margin: 0 auto; background-color: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }
            h1 { color: #333; border-bottom: 3px solid #4CAF50; padding-bottom: 10px; }
            h2 { color: #555; margin-top: 30px; }
            h3 { color: #666; margin-top: 20px; }
            table { border-collapse: collapse; width: 100%; margin-top: 15px; margin-bottom: 20px; }
            th, td { border: 1px solid #ddd; padding: 10px; text-align: left; }
            th { background-color: #4CAF50; color: white; font-weight: bold; }
            tr:nth-child(even) { background-color: #f9f9f9; }
            tr:hover { background-color: #f5f5f5; }
            .singleton { color: #4CAF50; font-weight: bold; }
            .scoped { color: #2196F3; font-weight: bold; }
            .transient { color: #FF9800; font-weight: bold; }
            .footer { margin-top: 30px; padding-top: 15px; border-top: 1px solid #ddd; font-size: 12px; color: #777; text-align: center; }
        </style>
    ");
    await context.Response.WriteAsync("</head><body>");
    await context.Response.WriteAsync("<div class='container'>");
    await context.Response.WriteAsync("<h1>Dependency Injection Container</h1>");
    await context.Response.WriteAsync("<p>All services registered in the application's DI container.</p>");
    
    // Таблица 1: Наши собственные сервисы
    await context.Response.WriteAsync("<h2>Custom Services (Registered by StudentPortal)</h2>");
    await context.Response.WriteAsync("<table>");
    await context.Response.WriteAsync("<tr><th>#</th><th>Service Type</th><th>Lifetime</th><th>Implementation Type</th><th>Status</th></tr>");
    
    var customServices = new List<(Type ServiceType, ServiceLifetime Lifetime, Type ImplementationType, string Status)>
    {
        (typeof(IDateTimeService), ServiceLifetime.Singleton, typeof(DateTimeService), "Active"),
        (typeof(IEnvironmentReportService), ServiceLifetime.Scoped, typeof(EnvironmentReportService), "Active")
    };
    
    int customIndex = 1;
    foreach (var service in customServices)
    {
        string lifetimeClass = service.Lifetime.ToString().ToLower();
        await context.Response.WriteAsync($"<tr>");
        await context.Response.WriteAsync($"<td>{customIndex}</td>");
        await context.Response.WriteAsync($"<td><strong>{service.ServiceType.Name}</strong></td>");
        await context.Response.WriteAsync($"<td class='{lifetimeClass}'>{service.Lifetime}</td>");
        await context.Response.WriteAsync($"<td>{service.ImplementationType.Name}</td>");
        await context.Response.WriteAsync($"<td>{service.Status}</td>");
        await context.Response.WriteAsync($"</tr>");
        customIndex++;
    }
    await context.Response.WriteAsync("</table>");
    
    // Таблица 2: Стандартные сервисы ASP.NET Core
    await context.Response.WriteAsync("<h2>System Services (ASP.NET Core Built-in)</h2>");
    await context.Response.WriteAsync("<table>");
    await context.Response.WriteAsync("<tr><th>#</th><th>Service Type</th><th>Lifetime</th><th>Description</th></tr>");
    
    var systemServices = new List<(Type ServiceType, ServiceLifetime Lifetime, string Description)>
    {
        (typeof(IWebHostEnvironment), ServiceLifetime.Singleton, "Application hosting environment"),
        (typeof(ILogger<>), ServiceLifetime.Singleton, "Logging infrastructure"),
        (typeof(IServiceProvider), ServiceLifetime.Singleton, "Service provider root"),
        (typeof(IApplicationBuilder), ServiceLifetime.Singleton, "Application builder"),
        (typeof(IHttpContextAccessor), ServiceLifetime.Singleton, "HTTP context accessor"),
        (typeof(IConfiguration), ServiceLifetime.Singleton, "Configuration provider")
    };
    
    int systemIndex = 1;
    foreach (var service in systemServices)
    {
        string lifetimeClass = service.Lifetime.ToString().ToLower();
        await context.Response.WriteAsync($"<tr>");
        await context.Response.WriteAsync($"<td>{systemIndex}</td>");
        await context.Response.WriteAsync($"<td><strong>{service.ServiceType.Name}</strong></td>");
        await context.Response.WriteAsync($"<td class='{lifetimeClass}'>{service.Lifetime}</td>");
        await context.Response.WriteAsync($"<td>{service.Description}</td>");
        await context.Response.WriteAsync($"</tr>");
        systemIndex++;
    }
    await context.Response.WriteAsync("</table>");
    
    // Таблица 3: Все зарегистрированные сервисы
    await context.Response.WriteAsync("<h2>All Registered Services (First 30 from Startup)</h2>");
    await context.Response.WriteAsync("<p><small>Complete list of services registered during application startup.</small></p>");
    await context.Response.WriteAsync("<table>");
    await context.Response.WriteAsync("<tr><th>#</th><th>Service Type</th><th>Lifetime</th><th>Implementation Type / Factory</th></tr>");
    
    int serviceCount = 0;
    int displayCount = 0;
    
    foreach (var service in serviceCollection)
    {
        serviceCount++;
        if (displayCount++ >= 30) continue;
        
        string implementation = service.ImplementationType?.Name ?? 
                               (service.ImplementationFactory != null ? "Factory Method" : "N/A");
        
        await context.Response.WriteAsync($"<tr>");
        await context.Response.WriteAsync($"<td>{serviceCount}</td>");
        await context.Response.WriteAsync($"<td><strong>{service.ServiceType?.Name ?? "Unknown"}</strong></td>");
        
        string lifetimeClass = service.Lifetime.ToString().ToLower();
        await context.Response.WriteAsync($"<td class='{lifetimeClass}'>{service.Lifetime}</td>");
        await context.Response.WriteAsync($"<td>{implementation}</td>");
        await context.Response.WriteAsync($"</tr>");
    }
    await context.Response.WriteAsync("</table>");
    
    // Статистика
    await context.Response.WriteAsync("<div style='background-color: #e8f5e9; padding: 15px; border-radius: 5px; margin-top: 20px;'>");
    await context.Response.WriteAsync("<h3>Statistics</h3>");
    await context.Response.WriteAsync($"<p><strong>Total services registered during startup:</strong> <span style='font-size: 20px; color: #4CAF50;'>{serviceCount}</span></p>");
    
    // Подсчет по типам lifetime
    int singletonCount = 0, scopedCount = 0, transientCount = 0;
    foreach (var service in serviceCollection)
    {
        switch (service.Lifetime)
        {
            case ServiceLifetime.Singleton: singletonCount++; break;
            case ServiceLifetime.Scoped: scopedCount++; break;
            case ServiceLifetime.Transient: transientCount++; break;
        }
    }
    
    await context.Response.WriteAsync("<p><strong>Services by lifetime:</strong></p>");
    await context.Response.WriteAsync("<ul>");
    await context.Response.WriteAsync($"<li class='singleton'>Singleton: {singletonCount} services</li>");
    await context.Response.WriteAsync($"<li class='scoped'>Scoped: {scopedCount} services</li>");
    await context.Response.WriteAsync($"<li class='transient'>Transient: {transientCount} services</li>");
    await context.Response.WriteAsync("</ul>");
    await context.Response.WriteAsync("</div>");
    
    // Демонстрация использования сервиса
    await context.Response.WriteAsync("<div style='background-color: #e3f2fd; padding: 15px; border-radius: 5px; margin-top: 20px;'>");
    await context.Response.WriteAsync("<h3>Service Usage Demo</h3>");
    
    try
    {
        var dateTimeService = app.Services.GetRequiredService<IDateTimeService>();
        await context.Response.WriteAsync($"<p><strong>IDateTimeService.GetTime():</strong> {dateTimeService.GetTime()}</p>");
        await context.Response.WriteAsync($"<p><strong>IDateTimeService.GetDate():</strong> {dateTimeService.GetDate()}</p>");
        
        var env = app.Services.GetRequiredService<IWebHostEnvironment>();
        await context.Response.WriteAsync($"<p><strong>Current Environment:</strong> {env.EnvironmentName}</p>");
    }
    catch (Exception ex)
    {
        await context.Response.WriteAsync($"<p style='color: red;'>Error accessing services: {ex.Message}</p>");
    }
    
    await context.Response.WriteAsync("</div>");
    
    await context.Response.WriteAsync("<div class='footer'>");
    await context.Response.WriteAsync("<p>StudentPortal.Diagnostics | ASP.NET Core 10 | Middleware Pipeline Demo</p>");
    await context.Response.WriteAsync("</div>");
    await context.Response.WriteAsync("</div>");
    await context.Response.WriteAsync("</body></html>");
});

app.Run();