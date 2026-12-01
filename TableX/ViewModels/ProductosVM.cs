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
    // Una opción del desplegable de tipo: el valor que entiende la API y el texto que se ve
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

    // Pestaña Productos: añadir productos y ver los que hay
    public class ProductosVM : ViewModelBase
    {
        private readonly NavigationVM _navigation;
        private readonly ProductoService _productos;

        public ProductosVM(NavigationVM navigation)
        {
            _navigation = navigation;
            _productos = new ProductoService(HttpService.Client);

            CrearProductoCommand = new RelayCommand(async _ => await CrearProductoAsync(), _ => !IsBusy);

            // Se cargan al abrir la pestaña (el ViewModel se crea cada vez que se pulsa)
            _ = LoadProductosAsync();
        }

        // Ordenados por nombre
        public ObservableCollection<Producto> Productos { get; } = new ObservableCollection<Producto>();

        // "12 productos" en la cabecera del listado
        public string TotalText => Productos.Count == 1 ? "1 producto" : $"{Productos.Count} productos";

        public IReadOnlyList<TipoOption> Tipos { get; } = new List<TipoOption>
        {
            new TipoOption("comestible", "Comestible"),
            new TipoOption("bebida", "Bebida"),
        };

        public RelayCommand CrearProductoCommand { get; }

        // ---------- Formulario "Añadir producto" ----------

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

        // "comestible" o "bebida" (SelectedValue del desplegable)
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

        // Texto tal cual lo escribe el usuario: "1,50" o "1.50"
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

        // ---------- Estado ----------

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

        // Texto bajo el listado: cargando, sin productos o error. null = no se muestra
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

            // Mismas reglas que la API (ProductoRequest)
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

                // Se inserta en su sitio para que el listado siga ordenado por nombre
                var index = Productos.TakeWhile(p =>
                    string.Compare(p.Name, nuevo.Name, StringComparison.CurrentCultureIgnoreCase) < 0).Count();
                Productos.Insert(index, nuevo);
                StatusMessage = null;

                // Formulario limpio para el siguiente (el tipo se mantiene)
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

        // Acepta coma o punto como decimal y como máximo 2 decimales: "1,5" "1.50" "12"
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
            // 400 datos no válidos, 401 sin token, 403 sin permiso, 500...
            HttpRequestException { StatusCode: not null } http => $"Error del servidor ({(int)http.StatusCode.Value})",
            HttpRequestException => "No se puede conectar con el servidor",
            TaskCanceledException => "El servidor no responde",
            _ => $"Error inesperado: {ex.Message}",
        };
    }
}
