using Newtonsoft.Json;
using FacturacionApp.Models;
using System.Collections.ObjectModel;

namespace FacturacionApp.Services
{
    public class OfflineStorageService
    {
        private readonly string _pendingFilePath;
        private readonly string _cachedHistoryFilePath;

        public OfflineStorageService()
        {
            _pendingFilePath = Path.Combine(FileSystem.AppDataDirectory, "pending_readings.json");
            _cachedHistoryFilePath = Path.Combine(FileSystem.AppDataDirectory, "cached_history.json");
        }

        // --- PENDING READINGS (Por sincronizar) ---

        public async Task SavePendingReadingAsync(LecturaInsertable lectura)
        {
            var pending = await GetPendingReadingsAsync();
            pending.Add(lectura);
            var json = JsonConvert.SerializeObject(pending);
            await File.WriteAllTextAsync(_pendingFilePath, json);
        }

        public async Task<List<LecturaInsertable>> GetPendingReadingsAsync()
        {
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
            if (File.Exists(_pendingFilePath))
            {
                File.Delete(_pendingFilePath);
            }
        }

        public async Task RemovePendingReadingAsync(LecturaInsertable lectura)
        {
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

        // --- CACHED HISTORY (Historial remoto guardado localmente) ---

        public async Task SaveCachedHistoryAsync(List<LecturaInsertable> history)
        {
            try
            {
                var json = JsonConvert.SerializeObject(history);
                await File.WriteAllTextAsync(_cachedHistoryFilePath, json);
            }
            catch { /* Ignorar si falla la escritura del caché */ }
        }

        public async Task<List<LecturaInsertable>> GetCachedHistoryAsync()
        {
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
