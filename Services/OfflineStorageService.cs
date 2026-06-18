using Newtonsoft.Json;
using FacturacionApp.Models;
using System.Collections.ObjectModel;

namespace FacturacionApp.Services
{
    public class OfflineStorageService
    {
        private string _pendingFilePath = string.Empty;
        private string _cachedHistoryFilePath = string.Empty;
        private bool _isInitialized = false;

        public OfflineStorageService()
        {
            // La inicialización real ocurre en EnsureInitialized()
        }

        public void EnsureInitialized()
        {
            if (_isInitialized) return;

            string baseDir;
            #if ANDROID
            try 
            {
                // Usar la ruta de archivos externos propia de la app.
                // Esta ruta NO se borra al "Limpiar Datos" o "Limpiar Caché" en Android.
                // Además, no requiere el permiso de "Acceso a todos los archivos" que causa errores.
                var context = Android.App.Application.Context;
                var externalDir = context.GetExternalFilesDir(null)?.AbsolutePath;
                baseDir = Path.Combine(externalDir ?? FileSystem.AppDataDirectory, "FacturacionData");
                
                if (!Directory.Exists(baseDir))
                {
                    Directory.CreateDirectory(baseDir);
                }
            }
            catch 
            {
                baseDir = Path.Combine(FileSystem.AppDataDirectory, "FacturacionData");
            }
            #else
            baseDir = Path.Combine(FileSystem.AppDataDirectory, "FacturacionData");
            #endif

            if (!Directory.Exists(baseDir)) Directory.CreateDirectory(baseDir);

            _pendingFilePath = Path.Combine(baseDir, "lecturas_pendientes.json");
            _cachedHistoryFilePath = Path.Combine(baseDir, "historial_local.json");
            _isInitialized = true;
        }

        // --- PENDING READINGS ---

        public async Task SavePendingReadingAsync(LecturaInsertable lectura)
        {
            EnsureInitialized();
            var pending = await GetPendingReadingsAsync();
            pending.Add(lectura);
            var json = JsonConvert.SerializeObject(pending);
            await File.WriteAllTextAsync(_pendingFilePath, json);
        }

        public async Task<List<LecturaInsertable>> GetPendingReadingsAsync()
        {
            EnsureInitialized();
            if (!File.Exists(_pendingFilePath)) return new List<LecturaInsertable>();
            
            try 
            {
                var json = await File.ReadAllTextAsync(_pendingFilePath);
                return JsonConvert.DeserializeObject<List<LecturaInsertable>>(json) ?? new List<LecturaInsertable>();
            }
            catch 
            {
                return new List<LecturaInsertable>();
            }
        }

        public async Task ClearPendingReadingsAsync()
        {
            EnsureInitialized();
            if (File.Exists(_pendingFilePath))
            {
                File.Delete(_pendingFilePath);
            }
        }

        public async Task RemovePendingReadingAsync(LecturaInsertable lectura)
        {
            EnsureInitialized();
            var pending = await GetPendingReadingsAsync();
            var itemToRemove = pending.FirstOrDefault(p => 
                p.ClienteId == lectura.ClienteId && 
                p.Valor == lectura.Valor && 
                p.Fecha == lectura.Fecha);

            if (itemToRemove != null)
            {
                pending.Remove(itemToRemove);
                var json = JsonConvert.SerializeObject(pending);
                await File.WriteAllTextAsync(_pendingFilePath, json);
            }
        }

        // --- CACHED HISTORY ---

        public async Task SaveCachedHistoryAsync(List<LecturaInsertable> history)
        {
            EnsureInitialized();
            try
            {
                var json = JsonConvert.SerializeObject(history);
                await File.WriteAllTextAsync(_cachedHistoryFilePath, json);
            }
            catch { }
        }

        public async Task<List<LecturaInsertable>> GetCachedHistoryAsync()
        {
            EnsureInitialized();
            if (!File.Exists(_cachedHistoryFilePath)) return new List<LecturaInsertable>();
            
            try 
            {
                var json = await File.ReadAllTextAsync(_cachedHistoryFilePath);
                return JsonConvert.DeserializeObject<List<LecturaInsertable>>(json) ?? new List<LecturaInsertable>();
            }
            catch 
            {
                return new List<LecturaInsertable>();
            }
        }
    }
}
