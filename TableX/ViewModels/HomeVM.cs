using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Net.Http;
using System.Threading.Tasks;
using TableX.Models;
using TableX.Services;
using TableX.Utilities;

namespace TableX.ViewModels
{
    // Pantalla de inicio: saludo y mesas
    public class HomeVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly MesaService _mesas;

        // Hora a la que se abre la pantalla
        private readonly DateTime _now = DateTime.Now;

        public HomeVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _mesas = new MesaService(HttpService.Client);

            AbrirMesaCommand = new RelayCommand(p => AbrirMesa(p as Mesa));

            _ = LoadMesasAsync();
        }

        public ObservableCollection<Mesa> Mesas { get; } = new ObservableCollection<Mesa>();

        public RelayCommand AbrirMesaCommand { get; }

        // Mensaje en medio: cargando, sin mesas o error
        private string? _statusMessage;
        public string? StatusMessage
        {
            get => _statusMessage;
            private set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        private async Task LoadMesasAsync()
        {
            try
            {
                StatusMessage = "Cargando mesas...";

                var mesas = await _mesas.GetAllAsync();

                Mesas.Clear();
                foreach (var mesa in mesas)
                    Mesas.Add(mesa);

                StatusMessage = Mesas.Count == 0 ? "No hay mesas" : null;
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                StatusMessage = $"No se han podido cargar las mesas: error del servidor ({(int)ex.StatusCode.Value})";
            }
            catch (HttpRequestException)
            {
                StatusMessage = "No se puede conectar con el servidor";
            }
            catch (TaskCanceledException)
            {
                StatusMessage = "El servidor no responde";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error inesperado: {ex.Message}";
            }
        }

        private void AbrirMesa(Mesa? mesa)
        {
            if (mesa == null)
                return;

            // TODO: abrir la mesa (pedido, comandas...)
        }

        public string UserName => SessionUser.Username ?? string.Empty;

        // De 20:00 a 5:59
        private bool IsNight => _now.Hour >= 20 || _now.Hour < 6;

        // "Buenos días, caja"
        public string Greeting
        {
            get
            {
                string saludo;

                if (IsNight)
                    saludo = "Buenas noches";
                else if (_now.Hour < 14)
                    saludo = "Buenos días";
                else
                    saludo = "Buenas tardes";

                return $"{saludo}, {UserName}";
            }
        } 

        public string GreetingIcon => IsNight ? NavIcons.Moon : NavIcons.Sun;

        // "Martes, 10 de noviembre de 2026"
        public string TodayText
        {
            get
            {
                var text = _now.ToString("dddd, d 'de' MMMM 'de' yyyy", new CultureInfo("es-ES"));
                return char.ToUpper(text[0]) + text.Substring(1);
            }
        }
    }
}
