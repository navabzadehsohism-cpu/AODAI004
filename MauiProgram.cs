using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using AODAI004.Data;

namespace AODAI004;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        var connectionString = "Data Source=PC-AOD;Initial Catalog=AODAI004_DB;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString));

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}