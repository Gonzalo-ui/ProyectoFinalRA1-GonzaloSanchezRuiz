using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Backend.Wpf
{
    public class SmartphoneModel
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("modelo")]
        public string? Model { get; set; }

        [JsonPropertyName("marca")]
        public string? Brand { get; set; }

        [JsonPropertyName("sistemaOperativo")]
        public string? OperatingSystem { get; set; }

        [JsonPropertyName("precio")]
        public decimal Price { get; set; }

        [JsonPropertyName("stock")]
        public int Stock { get; set; }

        [JsonPropertyName("estado")]
        public string? Condition { get; set; }

        [JsonPropertyName("activo")]
        public bool Active { get; set; } = true;
    }

    public class UserItem
    {
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;
    }

    public partial class MainWindow : Window
    {
        private static readonly HttpClient client = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };
        private string? _token;
        private string _role = "User";
        private List<SmartphoneModel> _allSmartphones = new();
        private string _currentSort = "";
        private bool _sortAscending = true;

        public MainWindow()
        {
            InitializeComponent();
            ShowConsoleView(">> Inicia sesión en la pestaña 'Acceso y Usuarios' y luego pulsa 'Cargar Catálogo' o consulta la IA.");
        }

        private void ShowConsoleView(string text)
        {
            ScrollCatalog.Visibility = Visibility.Collapsed;
            BorderConsole.Visibility = Visibility.Visible;
            TxtResults.Text = text;
        }

        private void ShowCatalogView()
        {
            BorderConsole.Visibility = Visibility.Collapsed;
            ScrollCatalog.Visibility = Visibility.Visible;
        }

        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string user = TxtUser.Text.Trim();
            string pass = TxtPass.Password;

            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            {
                MessageBox.Show("Escribe un usuario y contraseña para registrarte.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                TxtAuthMessage.Text = $">> Registrando usuario '{user}'...";
                var response = await client.PostAsJsonAsync("api/auth/register", new { Usuario = user, Password = pass });

                if (response.IsSuccessStatusCode)
                {
                    TxtAuthMessage.Text = $">> ¡Usuario '{user}' registrado con éxito! Ya puedes iniciar sesión.";
                    if (_role == "Admin" && !string.IsNullOrEmpty(_token))
                        await LoadUsersAsync();
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    TxtAuthMessage.Text = $">> No se pudo registrar: {err}";
                }
            }
            catch (Exception ex)
            {
                TxtAuthMessage.Text = $">> Error de conexión: {ex.Message}";
            }
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string user = TxtUser.Text.Trim();
                string pass = TxtPass.Password;

                if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                {
                    MessageBox.Show("Por favor, rellena el usuario y la contraseña.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                TxtAuthMessage.Text = $">> Intentando login con '{user}'...";

                var response = await client.PostAsJsonAsync("api/auth/login", new { Usuario = user, Password = pass });

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    _token = result.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() : null;
                    _role = result.TryGetProperty("role", out var roleProp) ? roleProp.GetString() ?? "User" : "User";

                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

                    bool isAdmin = _role == "Admin";
                    BtnNewProduct.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                    PanelAdminUsers.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                    BtnLogout.Visibility = Visibility.Visible;

                    TxtStatus.Text = $" ● Autenticado ({_role})";
                    TxtStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
                    TxtAuthMessage.Text = $">> ¡Sesión iniciada como '{user}' (Rol: {_role})!";

                    await LoadConfigAsync();
                    if (isAdmin)
                        await LoadUsersAsync();
                }
                else
                {
                    TxtAuthMessage.Text = $">> Credenciales incorrectas. Código: {(int)response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                TxtAuthMessage.Text = $">> Error de conexión con la API:\n{ex.Message}";
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            _token = null;
            _role = "User";
            _allSmartphones.Clear();
            _currentSort = "";
            client.DefaultRequestHeaders.Authorization = null;

            TxtUser.Text = "";
            TxtPass.Password = "";
            TxtSearch.Text = "";
            BtnLogout.Visibility = Visibility.Collapsed;
            BtnNewProduct.Visibility = Visibility.Collapsed;
            PanelAdminUsers.Visibility = Visibility.Collapsed;
            ItemsUsers.ItemsSource = null;
            ItemsSmartphones.ItemsSource = null;

            TxtStatus.Text = " ● Desconectado";
            TxtStatus.Foreground = System.Windows.Media.Brushes.LightCoral;
            TxtAuthMessage.Text = ">> Sesión cerrada correctamente.";
            TxtActiveConfig.Text = "Inicia sesión para consultar el modo de persistencia y enrutamiento activos.";
            ShowConsoleView(">> Sesión cerrada. Inicia sesión para acceder al catálogo y la IA.");
        }

        private async void BtnRefreshUsers_Click(object sender, RoutedEventArgs e)
        {
            await LoadUsersAsync();
        }

        private async Task LoadUsersAsync()
        {
            try
            {
                var response = await client.GetAsync("api/auth/users");
                if (response.IsSuccessStatusCode)
                {
                    var users = await response.Content.ReadFromJsonAsync<List<UserItem>>();
                    ItemsUsers.ItemsSource = users;
                }
            }
            catch (Exception ex)
            {
                TxtAuthMessage.Text = $">> Error cargando usuarios: {ex.Message}";
            }
        }

        private async void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string username)
            {
                var confirm = MessageBox.Show($"¿Seguro que quieres eliminar al usuario '{username}'?",
                    "Confirmar eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (confirm != MessageBoxResult.Yes) return;

                try
                {
                    var response = await client.DeleteAsync($"api/auth/users/{Uri.EscapeDataString(username)}");
                    if (response.IsSuccessStatusCode)
                    {
                        TxtAuthMessage.Text = $">> Usuario '{username}' eliminado.";
                        await LoadUsersAsync();
                    }
                    else
                    {
                        string err = await response.Content.ReadAsStringAsync();
                        MessageBox.Show($"Error al eliminar: {err}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error de conexión: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnGetSmartphones_Click(object sender, RoutedEventArgs e)
        {
            await LoadSmartphonesAsync();
        }

        private async Task LoadSmartphonesAsync()
        {
            if (string.IsNullOrEmpty(_token))
            {
                MessageBox.Show("Debes iniciar sesión primero en la pestaña 'Acceso y Usuarios'.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                ShowConsoleView(">> Descargando catálogo de móviles...");
                var response = await client.GetAsync("api/smartphones");

                if (response.IsSuccessStatusCode)
                {
                    var smartphones = await response.Content.ReadFromJsonAsync<List<SmartphoneModel>>();

                    if (smartphones != null && smartphones.Count > 0)
                    {
                        _allSmartphones = smartphones;
                        ApplyFilterAndSort();
                    }
                    else
                    {
                        ShowConsoleView(">> La API devolvió una lista vacía de smartphones.");
                    }
                }
                else
                {
                    ShowConsoleView($">> Error al obtener el catálogo: {(int)response.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                ShowConsoleView($">> Excepción:\n{ex.Message}");
            }
        }

        private void ApplyFilterAndSort()
        {
            if (_allSmartphones.Count == 0) return;

            string query = TxtSearch.Text.Trim().ToLower();
            IEnumerable<SmartphoneModel> filtered = _allSmartphones;

            if (!string.IsNullOrEmpty(query))
            {
                filtered = filtered.Where(s =>
                    (s.Model != null && s.Model.ToLower().Contains(query)) ||
                    (s.Brand != null && s.Brand.ToLower().Contains(query)) ||
                    (s.OperatingSystem != null && s.OperatingSystem.ToLower().Contains(query)) ||
                    (s.Condition != null && s.Condition.ToLower().Contains(query)));
            }

            filtered = _currentSort switch
            {
                "price" => _sortAscending ? filtered.OrderBy(s => s.Price) : filtered.OrderByDescending(s => s.Price),
                "alpha" => _sortAscending ? filtered.OrderBy(s => s.Model) : filtered.OrderByDescending(s => s.Model),
                "brand" => _sortAscending ? filtered.OrderBy(s => s.Brand).ThenBy(s => s.Model) : filtered.OrderByDescending(s => s.Brand).ThenBy(s => s.Model),
                _ => filtered
            };

            ItemsSmartphones.ItemsSource = filtered.ToList();
            ShowCatalogView();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilterAndSort();
        }

        private void BtnSortPrice_Click(object sender, RoutedEventArgs e)
        {
            _sortAscending = _currentSort == "price" ? !_sortAscending : true;
            _currentSort = "price";
            ApplyFilterAndSort();
        }

        private void BtnSortAlpha_Click(object sender, RoutedEventArgs e)
        {
            _sortAscending = _currentSort == "alpha" ? !_sortAscending : true;
            _currentSort = "alpha";
            ApplyFilterAndSort();
        }

        private void BtnSortBrand_Click(object sender, RoutedEventArgs e)
        {
            _sortAscending = _currentSort == "brand" ? !_sortAscending : true;
            _currentSort = "brand";
            ApplyFilterAndSort();
        }

        private async void Card_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is SmartphoneModel selectedPhone)
            {
                var detailWin = new ProductDetailWindow(client, selectedPhone, _role == "Admin")
                {
                    Owner = this
                };

                if (detailWin.ShowDialog() == true)
                {
                    await LoadSmartphonesAsync();
                }
            }
        }

        private async void BtnNewProduct_Click(object sender, RoutedEventArgs e)
        {
            var detailWin = new ProductDetailWindow(client, null, _role == "Admin")
            {
                Owner = this
            };

            if (detailWin.ShowDialog() == true)
            {
                await LoadSmartphonesAsync();
            }
        }

        private async void BtnAskAi_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_token))
            {
                MessageBox.Show("Debes iniciar sesión primero para usar la IA.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string pregunta = TxtPrompt.Text;
                ShowConsoleView($">> Consultando vía MCP: \"{pregunta}\"...\n>> Esperando respuesta...");

                var response = await client.PostAsJsonAsync("api/ai/ask", new { Pregunta = pregunta });

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    string respuestaAi = result.TryGetProperty("respuesta", out var resProp) ? resProp.GetString() ?? "" : "Sin respuesta.";
                    ShowConsoleView($">> Respuesta:\n\n{respuestaAi}");
                }
                else
                {
                    string errorDetails = await response.Content.ReadAsStringAsync();
                    ShowConsoleView($">> Error del servidor IA. Código: {(int)response.StatusCode}\nDetalle: {errorDetails}");
                }
            }
            catch (Exception ex)
            {
                ShowConsoleView($">> Excepción al conectar con la IA:\n{ex.Message}");
            }
        }

        // --- PESTAÑA CONFIGURACIÓN E IMPORTACIÓN ---

        private async void BtnLoadConfig_Click(object sender, RoutedEventArgs e)
        {
            await LoadConfigAsync();
        }

        private async Task LoadConfigAsync()
        {
            if (string.IsNullOrEmpty(_token)) return;
            try
            {
                var response = await client.GetAsync("api/smartphones/config");
                if (response.IsSuccessStatusCode)
                {
                    var cfg = await response.Content.ReadFromJsonAsync<JsonElement>();
                    string persistence = cfg.TryGetProperty("persistenceMode", out var p) ? p.GetString() ?? "DataSet" : "DataSet";
                    string router = cfg.TryGetProperty("routerMode", out var r) ? r.GetString() ?? "Rules" : "Rules";
                    TxtActiveConfig.Text = $"• Persistencia activa: {persistence}   |   • Enrutador MCP activo: {router}";
                }
            }
            catch (Exception ex)
            {
                TxtActiveConfig.Text = $"Error consultando configuración: {ex.Message}";
            }
        }

        private async void BtnImportDataSet_Click(object sender, RoutedEventArgs e) => await RunImportAsync("dataset");
        private async void BtnImportMySql_Click(object sender, RoutedEventArgs e) => await RunImportAsync("mysql");
        private async void BtnImportAll_Click(object sender, RoutedEventArgs e) => await RunImportAsync("all");

        private async Task RunImportAsync(string target)
        {
            if (string.IsNullOrEmpty(_token))
            {
                MessageBox.Show("Debes iniciar sesión como Admin primero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                TxtConfigLog.Text = $">> Ejecutando importación CSV hacia '{target.ToUpper()}'...";
                var response = await client.PostAsync($"api/smartphones/import/{target}", null);

                if (response.IsSuccessStatusCode)
                {
                    var res = await response.Content.ReadFromJsonAsync<JsonElement>();
                    string msg = res.TryGetProperty("message", out var m) ? m.GetString() ?? "Importado." : "Importado.";
                    TxtConfigLog.Text = $">> [OK] {msg}";
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    TxtConfigLog.Text = $">> [ERROR {(int)response.StatusCode}] {err}";
                }
            }
            catch (Exception ex)
            {
                TxtConfigLog.Text = $">> [EXCEPCIÓN] {ex.Message}";
            }
        }
    }
}