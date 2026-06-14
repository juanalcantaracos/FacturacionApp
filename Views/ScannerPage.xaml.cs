using ZXing.Net.Maui;
using Newtonsoft.Json;
using FacturacionApp.Models;

namespace FacturacionApp.Views
{
    public partial class ScannerPage : ContentPage
    {
        public event EventHandler<QrPayload>? OnClientScanned;
        private bool _isProcessing = false;

        public ScannerPage()
        {
            InitializeComponent();
            barcodeReader.Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormats.TwoDimensional,
                AutoRotate = true,
                Multiple = false
            };
        }

        private void barcodeReader_BarcodesDetected(object sender, BarcodeDetectionEventArgs e)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            // Procesar todo en el hilo principal para evitar crasheos de navegación
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    // APAGAR EL DETECTOR inmediatamente para que no dispare más eventos
                    barcodeReader.IsDetecting = false;

                    var first = e.Results.FirstOrDefault();
                    if (first != null)
                    {
                        var payload = JsonConvert.DeserializeObject<QrPayload>(first.Value);
                        if (payload != null && payload.tipo == "arrendamiento")
                        {
                            // Notificar éxito
                            OnClientScanned?.Invoke(this, payload);
                            
                            // Cerrar el modal solo si todavía está en pantalla
                            if (Navigation.ModalStack.Count > 0)
                            {
                                await Navigation.PopModalAsync();
                            }
                            return;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error de escaneo: {ex.Message}");
                }

                // Si falló, permitir reintentar tras una breve pausa
                _isProcessing = false;
                barcodeReader.IsDetecting = true;
            });
        }

        private async void Cancel_Clicked(object sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }
    }
}
