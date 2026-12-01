using System;
using System.Collections.Generic;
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
    // Lista de usuarios: tabla con usuario, rol y acciones
    public class UserListVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly UserService _users;

        public UserListVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _users = new UserService(HttpService.Client);

            EditUserCommand = new RelayCommand(p => EditUser(p as UserInfo));
            CrearUsuarioCommand = new RelayCommand(async _ => await CrearUsuarioAsync(), _ => !IsCreating);

            // Se cargan al abrir la pantalla (el ViewModel se crea cada vez que se pulsa la pestaña)
            _ = LoadUsersAsync();
        }

        // ObservableCollection: si se añade o quita un usuario, la tabla se actualiza sola
        public ObservableCollection<UserInfo> Users { get; } = new ObservableCollection<UserInfo>();

        // ---------- Carga desde la API ----------

        private async Task LoadUsersAsync()
        {
            if (IsLoading)
                return;

            try
            {
                IsLoading = true;
                StatusMessage = "Cargando usuarios...";

                var users = await _users.GetAllAsync();

                Users.Clear();
                foreach (var user in users)
                    Users.Add(user);

                StatusMessage = Users.Count == 0 ? "No hay usuarios" : null;
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                // La API ha respondido con error (401 sin token, 403 sin permiso, 404 ruta mal, 500...)
                StatusMessage = $"Error del servidor ({(int)ex.StatusCode.Value})";
            }
            catch (HttpRequestException)
            {
                StatusMessage = "No se puede conectar con el servidor";
            }
            catch (TaskCanceledException)
            {
                // Han pasado los 15 s del Timeout de HttpService
                StatusMessage = "El servidor no responde";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error inesperado: {ex.Message}";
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
            private set
            {
                _isLoading = value;
                OnPropertyChanged();
            }
        }

        // Texto bajo la tabla: cargando, lista vacía o error. null = no se muestra nada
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

        // ---------- Acciones ----------

        // Cada fila pasa su UserInfo como CommandParameter
        public RelayCommand EditUserCommand { get; }

        // Panel de edición abierto. null = se ve la tabla; con valor = se ve el panel
        private UserEditVM? _editingUser;
        public UserEditVM? EditingUser
        {
            get => _editingUser;
            private set
            {
                _editingUser = value;
                OnPropertyChanged();
            }
        }

        private void EditUser(UserInfo? user)
        {
            if (user == null)
                return;

            EditingUser = new UserEditVM(user, _users, CloseEditor, OnUserSaved, OnUserDeleted);
        }

        private void CloseEditor() => EditingUser = null;

        // El panel ya lo ha guardado en la API: se cambia la fila por el usuario nuevo y se vuelve a la lista.
        // Se sustituye el objeto entero porque UserInfo no avisa a la tabla si cambian sus propiedades.
        private void OnUserSaved(UserInfo oldUser, UserInfo updated)
        {
            var index = Users.IndexOf(oldUser);
            if (index >= 0)
                Users[index] = updated;

            CloseEditor();
        }

        // El panel ya lo ha borrado en la API: se quita de la tabla y se vuelve a la lista
        private void OnUserDeleted(UserInfo user)
        {
            Users.Remove(user);
            StatusMessage = Users.Count == 0 ? "No hay usuarios" : null;
            CloseEditor();
        }

        // ---------- Formulario "Añadir usuario" ----------

        public RelayCommand CrearUsuarioCommand { get; }

        // Mismos roles que en el panel de editar
        public IReadOnlyList<RoleOption> Roles { get; } = new List<RoleOption>
        {
            new RoleOption("caja", "Caja"),
            new RoleOption("camarero", "Camarero"),
        };

        private string _newUsername = string.Empty;
        public string NewUsername
        {
            get => _newUsername;
            set
            {
                _newUsername = value;
                OnPropertyChanged();
            }
        }

        // 4 dígitos: el login de la app solo acepta PIN de 4 números
        private string _newPin = string.Empty;
        public string NewPin
        {
            get => _newPin;
            set
            {
                _newPin = value;
                OnPropertyChanged();
            }
        }

        // "caja" o "camarero" (SelectedValue del desplegable)
        private string? _newRole = "camarero";
        public string? NewRole
        {
            get => _newRole;
            set
            {
                _newRole = value;
                OnPropertyChanged();
            }
        }

        // Error o confirmación bajo el formulario. null = no se muestra
        private string? _formMessage;
        public string? FormMessage
        {
            get => _formMessage;
            private set
            {
                _formMessage = value;
                OnPropertyChanged();
            }
        }

        private bool _isCreating;
        public bool IsCreating
        {
            get => _isCreating;
            private set
            {
                _isCreating = value;
                OnPropertyChanged();

                // Sin esto el botón no se reactiva hasta que el usuario mueve el ratón
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private async Task CrearUsuarioAsync()
        {
            if (IsCreating)
                return;

            var username = NewUsername.Trim();

            // Mismas reglas que la API (CreateUserRequest) + PIN de 4 dígitos para poder entrar en la app
            if (username.Length < 3 || username.Length > 50)
            {
                FormMessage = "El nombre debe tener entre 3 y 50 caracteres";
                return;
            }

            if (NewPin.Length != LoginVM.PinLength || !NewPin.All(char.IsDigit))
            {
                FormMessage = $"El PIN debe tener {LoginVM.PinLength} números";
                return;
            }

            if (string.IsNullOrEmpty(NewRole))
            {
                FormMessage = "Elige un rol";
                return;
            }

            try
            {
                IsCreating = true;
                FormMessage = null;

                var nuevo = await _users.CreateAsync(username, NewPin, NewRole);

                Users.Add(nuevo);
                StatusMessage = null;

                // Formulario limpio para el siguiente (el rol se mantiene)
                NewUsername = string.Empty;
                NewPin = string.Empty;
                FormMessage = $"Usuario «{nuevo.Username}» creado";
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Conflict)
            {
                FormMessage = "Ya existe un usuario con ese nombre";
            }
            catch (HttpRequestException ex) when (ex.StatusCode != null)
            {
                // 400 datos no válidos, 401 sin token, 403 sin permiso, 500...
                FormMessage = $"No se ha podido crear: error del servidor ({(int)ex.StatusCode.Value})";
            }
            catch (HttpRequestException)
            {
                FormMessage = "No se puede conectar con el servidor";
            }
            catch (TaskCanceledException)
            {
                FormMessage = "El servidor no responde";
            }
            catch (Exception ex)
            {
                FormMessage = $"Error inesperado: {ex.Message}";
            }
            finally
            {
                IsCreating = false;
            }
        }
    }
}
