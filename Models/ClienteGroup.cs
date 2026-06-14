using FacturacionApp.Models;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Linq;

namespace FacturacionApp.Models
{
    public class LecturaModel : LecturaInsertable, INotifyPropertyChanged
    {
        public new event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class MonthGroup : ObservableCollection<LecturaModel>
    {
        public string MesNombre { get; private set; }
        public int MesNum { get; private set; }
        public int Anio { get; private set; }
        public decimal TotalMes { get; set; }
        
        // Consumo comparado con el mes total anterior
        public decimal ConsumoMensual { get; set; }
        public bool MostrarConsumo => ConsumoMensual > 0;

        public MonthGroup(string nombre, int num, int anio, decimal total, List<LecturaModel> lecturas) : base(lecturas)
        {
            MesNombre = nombre;
            MesNum = num;
            Anio = anio;
            TotalMes = total;
        }
    }

    public class ClienteGroup : ObservableCollection<MonthGroup>, INotifyPropertyChanged
    {
        private bool _isExpanded = false;
        private readonly List<MonthGroup> _allMonths;

        public string Nombre { get; private set; }
        public int ClienteId { get; private set; }
        public bool HasPendingSync { get; private set; }

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged();
                    UpdateCollection();
                }
            }
        }

        public string ExpandIcon => IsExpanded ? "−" : "+";

        public ClienteGroup(string nombre, int id, List<MonthGroup> months, bool initiallyExpanded = false) : base()
        {
            Nombre = nombre;
            ClienteId = id;
            _allMonths = months;
            _isExpanded = initiallyExpanded;
            HasPendingSync = _allMonths.Any(m => m.Any(l => l.Id == 0));
            UpdateCollection();
        }

        private void UpdateCollection()
        {
            this.Clear();
            if (_isExpanded)
            {
                foreach (var item in _allMonths)
                    this.Add(item);
            }
        }

        public new event PropertyChangedEventHandler? PropertyChanged;
        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
