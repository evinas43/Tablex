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
    // Pestaña Usuarios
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

            _ = LoadUsersAsync();
        }

        public ObservableCollection<UserInfo> Users { get; } = new ObservableCollection<UserInfo>();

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

        public RelayCommand EditUserCommand { get; }

        // null = se ve la tabla; con valor = se ve el panel de editar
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

        // Se cambia el objeto entero porque UserInfo no avisa a la tabla si cambia
        private void OnUserSaved(UserInfo oldUser, UserInfo updated)
        {
            var index = Users.IndexOf(oldUser);
            if (index >= 0)
                Users[index] = updated;

            CloseEditor();
        }

        private void OnUserDeleted(UserInfo user)
        {
            Users.Remove(user);
            StatusMessage = Users.Count == 0 ? "No hay usuarios" : null;
            CloseEditor();
        }

        public RelayCommand CrearUsuarioCommand { get; }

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

        // 4 números: el login solo deja escribir 4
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

            // Mismas reglas que la API, y PIN de 4 números para poder entrar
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

                // Se vacía el formulario (el rol se queda)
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
