using System;
using System.Linq;
using System.Net.Http;
using System.Security.Authentication;
using System.Threading.Tasks;
using TableX.Models;
using TableX.Services;
using TableX.Utilities;

namespace TableX.ViewModels
{
    public class LoginVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly AuthService _auth;

        public LoginVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _auth = new AuthService(HttpService.Client);

            LoginCommand = new RelayCommand(async _ => await Login());

            AddDigitCommand = new RelayCommand(p => AddDigit(p as string));
            DeleteDigitCommand = new RelayCommand(_ => DeleteDigit());
            ClearPinCommand = new RelayCommand(_ => ClearPin());
        }

        public RelayCommand LoginCommand { get; }
        public RelayCommand AddDigitCommand { get; }
        public RelayCommand DeleteDigitCommand { get; }
        public RelayCommand ClearPinCommand { get; }

        public string? Username { get; set; }

        public const int PinLength = 4;

        private string _pin = string.Empty;
        public string Pin
        {
            get => _pin;
            private set
            {
                _pin = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PinDots));
                OnPropertyChanged(nameof(PinCounter));
            }
        }

        // Un círculo por número: lleno si ya está escrito
        public bool[] PinDots => Enumerable.Range(0, PinLength).Select(i => i < _pin.Length).ToArray();

        public string PinCounter => $"{_pin.Length}/{PinLength}";

        // Públicos para usarlos también con el teclado del PC
        public void AddDigit(string? digit)
        {
            if (digit is { Length: 1 } && digit[0] >= '0' && digit[0] <= '9' && _pin.Length < PinLength)
                Pin += digit;
        }

        public void DeleteDigit()
        {
            if (_pin.Length > 0)
                Pin = _pin.Substring(0, _pin.Length - 1);
        }

        public void ClearPin() => Pin = string.Empty;

        private async Task Login()
        {
            // Para no hacer dos logins a la vez (pulsando Enter varias veces)
            if (IsLoading)
                return;

            if (string.IsNullOrWhiteSpace(Username) ||
                string.IsNullOrWhiteSpace(Pin))
            {
                ToastService.Instance.Show("Rellena todos los campos", "warning");
                return;
            }

            if (Pin.Length != PinLength)
            {
                ToastService.Instance.Show($"El PIN debe tener {PinLength} dígitos", "warning");
                return;
            }

            try
            {
                IsLoading = true;

                var login = await _auth.LoginAsync(Username.Trim(), Pin);

                if (login == null || string.IsNullOrEmpty(login.Token))
                {
                    ToastService.Instance.Show("Usuario o PIN incorrectos", "error");
                    ClearPin(); // para volver a escribirlo desde cero
                    return;
                }

                SessionUser.Username = login.User?.Username ?? Username.Trim();
                SessionUser.Role = login.User?.Role;
                SessionUser.Token = login.Token;

                HttpService.SetToken(login.Token);

                // Entra a la app. Aquí se podría separar Caja y Camarero según el rol
                _navigation.CurrentView = new ShellVM(_navigation);
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                ToastService.Instance.Show($"Error del servidor ({(int)ex.StatusCode.Value})", "error");
            }
            catch (HttpRequestException ex) when (ex.InnerException is AuthenticationException)
            {
                // El certificado HTTPS de desarrollo no es de confianza
                ToastService.Instance.Show("Certificado HTTPS no válido: ejecuta 'dotnet dev-certs https --trust'", "error");
            }
            catch (HttpRequestException)
            {
                // La API no está encendida o la URL está mal
                ToastService.Instance.Show("No se puede conectar con el servidor", "error");
            }
            catch (TaskCanceledException)
            {
                ToastService.Instance.Show("El servidor no responde", "error");
            }
            catch (Exception ex)
            {
                ToastService.Instance.Show($"Error inesperado: {ex.Message}", "error");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }
    }
}
