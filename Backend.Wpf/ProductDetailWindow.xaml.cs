using System;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Windows;

namespace Backend.Wpf
{
    public partial class ProductDetailWindow : Window
    {
        private readonly HttpClient _client;
        private readonly SmartphoneModel? _smartphone;
        private readonly bool _isAdmin;
        private readonly bool _isNew;

        public ProductDetailWindow(HttpClient client, SmartphoneModel? smartphone, bool isAdmin)
        {
            InitializeComponent();
            _client = client;
            _smartphone = smartphone;
            _isAdmin = isAdmin;
            _isNew = smartphone == null;

            LoadData();
            ConfigurePermissions();
        }

        private void LoadData()
        {
            if (_isNew)
            {
                TxtTitle.Text = "Nuevo producto";
                TxtId.Text = "Automático";
                CmbOS.Text = "Android";
                CmbCondition.Text = "Nuevo";
                ChkActive.IsChecked = true;
                BtnDelete.Visibility = Visibility.Collapsed;
            }
            else
            {
                TxtId.Text = _smartphone!.Id.ToString();
                TxtBrand.Text = _smartphone.Brand;
                TxtModel.Text = _smartphone.Model;
                TxtPrice.Text = _smartphone.Price.ToString(CultureInfo.InvariantCulture);
                TxtStock.Text = _smartphone.Stock.ToString();
                CmbOS.Text = _smartphone.OperatingSystem;
                CmbCondition.Text = string.IsNullOrWhiteSpace(_smartphone.Condition) ? "Nuevo" : _smartphone.Condition;
                ChkActive.IsChecked = _smartphone.Active;
            }
        }

        private void ConfigurePermissions()
        {
            if (!_isAdmin)
            {
                TxtTitle.Text = "Detalle del producto (Solo lectura)";
                TxtSubtitle.Text = "Inicia sesión como administrador para editar o eliminar.";
                TxtBrand.IsReadOnly = true;
                TxtModel.IsReadOnly = true;
                TxtPrice.IsReadOnly = true;
                TxtStock.IsReadOnly = true;
                CmbOS.IsEnabled = false;
                CmbCondition.IsEnabled = false;
                ChkActive.IsEnabled = false;

                BtnSave.Visibility = Visibility.Collapsed;
                BtnDelete.Visibility = Visibility.Collapsed;
                BtnCancel.Content = "Cerrar";
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBrand.Text) || string.IsNullOrWhiteSpace(TxtModel.Text))
            {
                MessageBox.Show("Marca y Modelo son obligatorios.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtPrice.Text.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal price) ||
                !int.TryParse(TxtStock.Text, out int stock))
            {
                MessageBox.Show("Precio o Stock no tienen un formato numérico válido.", "Validación", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var payload = new SmartphoneModel
            {
                Id = _isNew ? 0 : _smartphone!.Id,
                Brand = TxtBrand.Text.Trim(),
                Model = TxtModel.Text.Trim(),
                Price = price,
                Stock = stock,
                OperatingSystem = CmbOS.Text.Trim(),
                Condition = CmbCondition.Text.Trim(),
                Active = ChkActive.IsChecked ?? true
            };

            try
            {
                HttpResponseMessage response;
                if (_isNew)
                    response = await _client.PostAsJsonAsync("api/smartphones", payload);
                else
                    response = await _client.PutAsJsonAsync($"api/smartphones/{payload.Id}", payload);

                if (response.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Error al guardar ({(int)response.StatusCode}): {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error de conexión: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_smartphone == null) return;

            var confirm = MessageBox.Show($"¿Seguro que quieres eliminar '{_smartphone.Brand} {_smartphone.Model}'?",
                "Confirmar eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                var response = await _client.DeleteAsync($"api/smartphones/{_smartphone.Id}");
                if (response.IsSuccessStatusCode)
                {
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show($"No se pudo eliminar. Código: {(int)response.StatusCode}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error de conexión: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}