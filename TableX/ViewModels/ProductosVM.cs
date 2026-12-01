using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Input;
using TableX.Models;
using TableX.Services;
using TableX.Utilities;

namespace TableX.ViewModels
{
    // Opción del desplegable de tipo
    public class TipoOption
    {
        public TipoOption(string value, string label)
        {
            Value = value;
            Label = label;
        }

        public string Value { get; }
        public string Label { get; }
    }

    // Pestaña Productos
    public class ProductosVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly ProductoService _productos;

        public ProductosVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _productos = new ProductoService(HttpService.Client);

            CrearProductoCommand = new RelayCommand(async _ => await CrearProductoAsync(), _ => !IsBusy);

            _ = LoadProductosAsync();
        }

        public ObservableCollection<Producto> Productos { get; } = new ObservableCollection<Producto>();

        public string TotalText => Productos.Count == 1 ? "1 producto" : $"{Productos.Count} productos";

        public IReadOnlyList<TipoOption> Tipos { get; } = new List<TipoOption>
        {
            new TipoOption("comestible", "Comestible"),
            new TipoOption("bebida", "Bebida"),
        };

        public RelayCommand CrearProductoCommand { get; }

        private string _nombre = string.Empty;
        public string Nombre
        {
            get => _nombre;
            set
            {
                _nombre = value;
                OnPropertyChanged();
            }
        }

        private string? _tipo = "comestible";
        public string? Tipo
        {
            get => _tipo;
            set
            {
                _tipo = value;
                OnPropertyChanged();
            }
        }

        // Lo que escribe el usuario, "1,50" o "1.50"
        private string _precioText = string.Empty;
        public string PrecioText
        {
            get => _precioText;
            set
            {
                _precioText = value;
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

        private async Task LoadProductosAsync()
        {
            try
            {
                IsBusy = true;
                StatusMessage = "Cargando productos...";

                var productos = await _productos.GetAllAsync();

                Productos.Clear();
                foreach (var producto in productos.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase))
                    Productos.Add(producto);

                StatusMessage = Productos.Count == 0 ? "Todavía no hay productos" : null;
            }
            catch (Exception ex)
            {
                StatusMessage = ErrorText(ex);
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(TotalText));
            }
        }

        private async Task CrearProductoAsync()
        {
            if (IsBusy)
                return;

            // Mismas reglas que la API
            var nombre = Nombre.Trim();
            if (nombre.Length == 0 || nombre.Length > 100)
            {
                FormMessage = "Escribe un nombre (máximo 100 caracteres)";
                return;
            }

            if (string.IsNullOrEmpty(Tipo))
            {
                FormMessage = "Elige un tipo";
                return;
            }

            if (!TryParsePrecio(PrecioText, out var precio))
            {
                FormMessage = "Escribe un precio válido, por ejemplo 1,50";
                return;
            }

            try
            {
                IsBusy = true;
                FormMessage = null;

                var nuevo = await _productos.CreateAsync(nombre, Tipo, precio);

                // Se mete en su sitio para que siga ordenado
                var index = Productos.TakeWhile(p =>
                    string.Compare(p.Name, nuevo.Name, StringComparison.CurrentCultureIgnoreCase) < 0).Count();
                Productos.Insert(index, nuevo);
                StatusMessage = null;

                // Se vacía el formulario (el tipo se queda)
                Nombre = string.Empty;
                PrecioText = string.Empty;
                FormMessage = $"«{nuevo.Name}» añadido";
            }
            catch (Exception ex)
            {
                FormMessage = ErrorText(ex);
            }
            finally
            {
                IsBusy = false;
                OnPropertyChanged(nameof(TotalText));
            }
        }

        // Acepta coma o punto, y como mucho 2 decimales
        private static bool TryParsePrecio(string text, out decimal precio)
        {
            var normalizado = text.Trim().Replace(',', '.');

            return decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out precio)
                && precio >= 0
                && precio <= 99999999.99m
                && decimal.Round(precio, 2) == precio;
        }

        private static string ErrorText(Exception ex) => ex switch
        {
            HttpRequestException { StatusCode: not null } http => $"Error del servidor ({(int)http.StatusCode.Value})",
            HttpRequestException => "No se puede conectar con el servidor",
            TaskCanceledException => "El servidor no responde",
            _ => $"Error inesperado: {ex.Message}",
        };
    }
}
