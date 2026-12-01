using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Input;
using TableX.Models;
using TableX.Services;
using TableX.Utilities;

namespace TableX.ViewModels
{
    // Pestaña Mesas: añadir mesas y ver las que hay
    public class MesasVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly MesaService _mesas;

        public MesasVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _mesas = new MesaService(HttpService.Client);

            CrearMesaCommand = new RelayCommand(async _ => await CrearMesaAsync(), _ => !IsBusy);

            // Se cargan al abrir la pestaña (el ViewModel se crea cada vez que se pulsa)
            _ = LoadMesasAsync();
        }

        // Ordenadas por número
        public ObservableCollection<Mesa> Mesas { get; } = new ObservableCollection<Mesa>();

        // "12 mesas" en la cabecera del listado
        public string TotalText => Mesas.Count == 1 ? "1 mesa" : $"{Mesas.Count} mesas";

        public RelayCommand CrearMesaCommand { get; }

        // Cargando o creando: el botón "+" se desactiva
        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                _isBusy = value;
                OnPropertyChanged();

                // Sin esto el botón no se reactiva hasta que el usuario mueve el ratón
                CommandManager.InvalidateRequerySuggested();
            }
        }

        // Texto bajo el listado: cargando, sin mesas o error. null = no se muestra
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
            await RunAsync("Cargando mesas...", async () =>
            {
                var mesas = await _mesas.GetAllAsync();

                Mesas.Clear();
                foreach (var mesa in mesas.OrderBy(m => m.Numero))
                    Mesas.Add(mesa);
            });
        }

        private async Task CrearMesaAsync()
        {
            await RunAsync(null, async () =>
            {
                var nueva = await _mesas.CreateAsync();

                // Se inserta en su sitio para que el listado siga ordenado
                var index = Mesas.TakeWhile(m => m.Numero < nueva.Numero).Count();
                Mesas.Insert(index, nueva);
            });
        }

        // Lanza la llamada a la API mostrando el estado, y convierte los errores en un mensaje
        private async Task RunAsync(string? loadingMessage, Func<Task> action)
        {
            if (IsBusy)
                return;

            try
            {
                IsBusy = true;
                StatusMessage = loadingMessage;

                await action();

                StatusMessage = Mesas.Count == 0 ? "Todavía no hay mesas" : null;
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
            {
                // Otra caja ha creado ese número a la vez
                StatusMessage = "Ese número de mesa acaba de crearse, vuelve a intentarlo";
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                // 401 sin token, 403 sin permiso, 500...
                StatusMessage = $"Error del servidor ({(int)ex.StatusCode.Value})";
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
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(TotalText));
            }
        }
    }
}
