using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using TableX.ViewModels;

namespace TableX.Views
{
    public partial class UserListView : UserControl
    {
        public UserListView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
        }

        // PasswordBox no deja hacer Binding, así que el PIN se pasa a mano
        private void PinBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is UserListVM vm)
                vm.NewPin = PinBox.Password;
        }

        // Para vaciar la caja cuando se crea un usuario
        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (e.OldValue is UserListVM oldVm)
                oldVm.PropertyChanged -= OnViewModelPropertyChanged;

            if (e.NewValue is UserListVM newVm)
                newVm.PropertyChanged += OnViewModelPropertyChanged;
        }

        private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(UserListVM.NewPin) &&
                sender is UserListVM vm &&
                PinBox.Password != vm.NewPin)
            {
                PinBox.Password = vm.NewPin;
            }
        }
    }
}
