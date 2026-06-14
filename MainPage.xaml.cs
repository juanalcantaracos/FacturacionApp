using FacturacionApp.Models;
using FacturacionApp.Services;
using FacturacionApp.Views;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FacturacionApp
{
    public partial class MainPage : ContentPage, INotifyPropertyChanged
    {
        private readonly LecturaApiService _apiService;
        private readonly OfflineStorageService _offlineService;
        private QrPayload? _currentClient;
        
        public ObservableCollection<ClienteGroup> GroupedHistory { get; set; } = new();
        public ICommand RefreshCommand { get; }
        public ICommand ItemDetailCommand { get; }
        public ICommand ToggleGroupCommand { get; }

        private bool _isClientSelected = false;
        public bool IsClientSelected 
        { 
            get => _isClientSelected; 
            set { _isClientSelected = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsHomeVisible)); }
        }

        public bool IsHomeVisible => !IsClientSelected;

        private int _pendingSyncCount = 0;
        public int PendingSyncCount
        {
            get => _pendingSyncCount;
            set { _pendingSyncCount = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasPendingSync)); }
        }
        
        public bool HasPendingSync => PendingSyncCount > 0;

        public MainPage()
        {
            InitializeComponent();
            _apiService = new LecturaApiService();
            _offlineService = new OfflineStorageService();
            
            HistoryList.ItemsSource = GroupedHistory;
            RefreshCommand = new Command(async () => await CargarHistorialAsync());
            ItemDetailCommand = new Command<LecturaInsertable>(async (lectura) => await VerDetalleAsync(lectura));
            ToggleGroupCommand = new Command<ClienteGroup>((group) => 
            {
                bool wasExpanded = group.IsExpanded;
                if (!wasExpanded)
                {
                    // Si se está expandiendo, colapsamos todos los demás primero
                    foreach (var g in GroupedHistory)
                    {
                        if (g != group && g.IsExpanded)
                        {
                            g.IsExpanded = false;
                        }
                    }
                }
                group.IsExpanded = !wasExpanded;
            });
            
            BindingContext = this;

            MonthEntry.Text = DateTime.Now.Month.ToString();
            YearEntry.Text = DateTime.Now.Year.ToString();
            ServerIpEntry.Text = ConfiguracionService.ServerIp;

            Task.Run(async () => await CargarHistorialAsync());
            Task.Run(async () => await ActualizarEstadoSyncAsync());
        }

        private void OnItemLoaded(object sender, EventArgs e)
        {
            if (sender is View view)
            {
                view.Opacity = 0;
                view.TranslationY = 15;
                view.FadeTo(1, 350, Easing.CubicOut);
                view.TranslateTo(0, 0, 350, Easing.CubicOut);
            }
        }

        private async void OnSettingsClicked(object sender, EventArgs e)
        {
            if (SettingsPanel.IsVisible)
            {
                await SettingsPanel.FadeTo(0, 200, Easing.CubicIn);
                SettingsPanel.IsVisible = false;
            }
            else
            {
                SettingsPanel.Opacity = 0;
                SettingsPanel.TranslationY = -20;
                SettingsPanel.IsVisible = true;
                await Task.WhenAll(
                    SettingsPanel.FadeTo(1, 300, Easing.CubicOut),
                    SettingsPanel.TranslateTo(0, 0, 300, Easing.CubicOut)
                );
            }
        }

        private async void OnSaveSettingsClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServerIpEntry.Text))
            {
                await DisplayAlert("Error", "Ingrese una IP válida", "OK");
                return;
            }

            ConfiguracionService.ServerIp = ServerIpEntry.Text.Trim();
            SettingsPanel.IsVisible = false;
            
            await DisplayAlert("Éxito", "Configuración de red guardada.", "OK");
            await CargarHistorialAsync(); // Intentar cargar con la nueva IP
        }

        private async Task ActualizarEstadoSyncAsync()
        {
            var pending = await _offlineService.GetPendingReadingsAsync();
            MainThread.BeginInvokeOnMainThread(() => {
                PendingSyncCount = pending.Count;
            });
        }

        private async void OnScanClicked(object sender, EventArgs e)
        {
            try
            {
                var scannerPage = new ScannerPage();
                scannerPage.OnClientScanned += async (s, payload) =>
                {
                    _currentClient = payload;
                    MainThread.BeginInvokeOnMainThread(async () => {
                        ClientNameLabel.Text = payload.nombre;
                        
                        // Animations
                        CapturePanel.Opacity = 0;
                        CapturePanel.TranslationY = 50;
                        CapturePanel.IsVisible = true;
                        
                        IsClientSelected = true;
                        HistoryTitle.Text = "Historial del Cliente";
                        ReadingValueEntry.Text = string.Empty;
                        
                        await Task.WhenAll(
                            CapturePanel.FadeTo(1, 400, Easing.CubicOut),
                            CapturePanel.TranslateTo(0, 0, 400, Easing.CubicOut)
                        );
                        
                        ReadingValueEntry.Focus();
                    });
                    await CargarHistorialAsync();
                };
                await Navigation.PushModalAsync(scannerPage);
            }
            catch (Exception ex) { await DisplayAlert("Error", ex.Message, "OK"); }
        }

        private async Task CargarHistorialAsync()
        {
            try
            {
                MainThread.BeginInvokeOnMainThread(() => HistoryRefresh.IsRefreshing = true);
                
                // 1. Intentar Traer datos remotos
                var remoteLecturas = await _apiService.ObtenerLecturasAsync();
                
                // 2. Lógica de Caché Offline
                if (remoteLecturas != null && remoteLecturas.Count > 0)
                {
                    await _offlineService.SaveCachedHistoryAsync(remoteLecturas);
                }
                else
                {
                    var cached = await _offlineService.GetCachedHistoryAsync();
                    if (cached != null && cached.Count > 0)
                    {
                        remoteLecturas = cached;
                    }
                }

                // 3. Traer lecturas locales pendientes
                var localPending = await _offlineService.GetPendingReadingsAsync();
                
                // Convertir a modelo
                var allData = remoteLecturas.Concat(localPending).OrderBy(x => x.Fecha).ToList();
                var modelList = new List<LecturaModel>();

                foreach (var current in allData)
                {
                    modelList.Add(new LecturaModel 
                    { 
                        Id = current.Id, 
                        ClienteId = current.ClienteId, 
                        ClienteNombre = current.ClienteNombre,
                        Anio = current.Anio,
                        Mes = current.Mes,
                        Valor = current.Valor,
                        Fecha = current.Fecha
                    });
                }

                // Si estamos en la pantalla de captura, el usuario solicitó no ver el historial
                if (_currentClient != null)
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        GroupedHistory.Clear();
                        HistoryRefresh.IsRefreshing = false;
                    });
                    return;
                }

                // Filtrar (Solo llegaremos aquí si estamos en la pantalla de Inicio)
                var filtered = modelList.ToList();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    GroupedHistory.Clear();
                    
                    var clientGroups = filtered
                        .GroupBy(l => l.ClienteNombre?.Trim() ?? "Desconocido")
                        .OrderBy(g => g.Key);

                    foreach (var clientGroup in clientGroups)
                    {
                        // Agrupar por mes
                        var monthGroupings = clientGroup
                            .GroupBy(l => new { l.Anio, l.Mes })
                            .OrderByDescending(g => g.Key.Anio).ThenByDescending(g => g.Key.Mes)
                            .ToList();

                        var processedMonths = new List<MonthGroup>();

                        foreach (var monthGrp in monthGroupings)
                        {
                            // 1. Calcular el Total del Mes Actual (Suma de todas sus lecturas)
                            decimal totalMesActual = monthGrp.Sum(x => x.Valor);
                            
                            var monthObj = new MonthGroup(
                                GetNombreMes(monthGrp.Key.Mes) + " " + monthGrp.Key.Anio, 
                                monthGrp.Key.Mes, 
                                monthGrp.Key.Anio, 
                                totalMesActual,
                                monthGrp.OrderByDescending(x => x.Fecha).ToList()
                            );

                            // 2. Buscar el mes exactamente anterior
                            int mesAnterior = monthGrp.Key.Mes == 1 ? 12 : monthGrp.Key.Mes - 1;
                            int anioAnterior = monthGrp.Key.Mes == 1 ? monthGrp.Key.Anio - 1 : monthGrp.Key.Anio;

                            var grupoMesAnterior = monthGroupings.FirstOrDefault(g => g.Key.Anio == anioAnterior && g.Key.Mes == mesAnterior);

                            if (grupoMesAnterior != null)
                            {
                                // Calcular el Total del Mes Anterior
                                decimal totalMesAnterior = grupoMesAnterior.Sum(x => x.Valor);
                                
                                // El consumo del mes es la diferencia entre los totales
                                if (totalMesActual >= totalMesAnterior)
                                {
                                    monthObj.ConsumoMensual = totalMesActual - totalMesAnterior;
                                }
                            }

                            processedMonths.Add(monthObj);
                        }

                        // Si hay un cliente seleccionado, SIEMPRE expandimos el grupo para asegurar visibilidad
                        bool shouldExpand = _currentClient != null;
                        
                        GroupedHistory.Add(new ClienteGroup(clientGroup.Key, clientGroup.First().ClienteId, processedMonths, shouldExpand));
                    }
                    HistoryRefresh.IsRefreshing = false;
                });
            }
            catch { MainThread.BeginInvokeOnMainThread(() => HistoryRefresh.IsRefreshing = false); }
        }

        private string GetNombreMes(int mes)
        {
            string[] meses = { "", "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };
            return meses[mes];
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (_currentClient == null || string.IsNullOrWhiteSpace(ReadingValueEntry.Text) || !decimal.TryParse(ReadingValueEntry.Text, out decimal valor))
            {
                await DisplayAlert("Error", "Datos inválidos", "OK");
                return;
            }

            var lectura = new LecturaInsertable
            {
                ClienteId = _currentClient.id,
                ClienteNombre = _currentClient.nombre,
                Anio = int.Parse(YearEntry.Text),
                Mes = int.Parse(MonthEntry.Text),
                Valor = valor,
                Fecha = DateTime.Now
            };

            await _offlineService.SavePendingReadingAsync(lectura);
            await DisplayAlert("Éxito", "Guardado en el teléfono.", "OK");
            
            ReadingValueEntry.Text = string.Empty;
            
            // Redirigir al inicio después de guardar
            _currentClient = null;
            IsClientSelected = false;
            HistoryTitle.Text = "Historial";
            CapturePanel.IsVisible = false;

            await ActualizarEstadoSyncAsync();
            await CargarHistorialAsync();
        }

        private async void OnSyncClicked(object sender, EventArgs e)
        {
            if (!HasPendingSync) return; // Bloquear si está deshabilitado

            var pending = await _offlineService.GetPendingReadingsAsync();
            if (pending.Count == 0) { await DisplayAlert("Info", "Sin datos pendientes", "OK"); return; }

            int successCount = 0;
            foreach (var item in pending) if (await _apiService.RegistrarLecturaAsync(item)) successCount++;

            if (successCount == pending.Count) {
                await _offlineService.ClearPendingReadingsAsync();
                await DisplayAlert("Éxito", $"Se sincronizaron {successCount} registros correctamente.", "OK");
            }
            else
            {
                await DisplayAlert("Error de Conexión", $"Falló la sincronización. Asegúrese de que la IP del servidor sea correcta y esté conectado a la red.\n\nSe enviaron {successCount} de {pending.Count}.", "OK");
            }
            await ActualizarEstadoSyncAsync();
            await CargarHistorialAsync();
        }

        private async Task VerDetalleAsync(LecturaInsertable lectura)
        {
            string status = lectura.Id == 0 ? "PENDIENTE" : "Sincronizado";
            string msj = $"Cliente: {lectura.ClienteNombre}\nEstado: {status}\nFecha: {lectura.Fecha:dd/MM/yyyy HH:mm}\nValor: {lectura.Valor:N0}";
            
            if (lectura.Id == 0) {
                if (await DisplayAlert("Detalle", msj, "Eliminar", "Cerrar")) {
                    bool confirm = await DisplayAlert("Confirmar", "¿Está seguro de que desea eliminar este registro pendiente?", "Sí, eliminar", "Cancelar");
                    if (confirm) {
                        await _offlineService.RemovePendingReadingAsync(lectura);
                        await CargarHistorialAsync();
                        await ActualizarEstadoSyncAsync();
                    }
                }
            } else await DisplayAlert("Detalle", msj, "Cerrar");
        }

        private async void OnHomeClicked(object sender, EventArgs e)
        {
            _currentClient = null;
            CapturePanel.IsVisible = false;
            IsClientSelected = false;
            HistoryTitle.Text = "Historial";
            await CargarHistorialAsync();
        }

        private async void OnRefreshClicked(object sender, EventArgs e) { await CargarHistorialAsync(); }

        public new event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
