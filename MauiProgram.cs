using Microsoft.Extensions.Logging;
using ZXing.Net.Maui.Controls;

namespace FacturacionApp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .UseBarcodeReader(); // Registrar el lector de códigos de barras

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
