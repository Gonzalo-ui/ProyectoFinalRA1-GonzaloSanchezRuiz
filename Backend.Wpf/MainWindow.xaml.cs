using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Windows;

namespace Backend.Wpf
{
    // Modelo ajustado a los nombres exactos que devuelve tu API en español
    public class SmartphoneModel
    {
        [System.Text.Json.Serialization.JsonPropertyName("modelo")]
        public string? Model { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("marca")]
        public string? Brand { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("sistemaOperativo")]
        public string? OperatingSystem { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("precio")]
        public decimal Price { get; set; }

        // NUEVOS CAMPOS AÑADIDOS
        [System.Text.Json.Serialization.JsonPropertyName("stock")]
        public int Stock { get; set; }

        [System.Text.Json.Serialization.JsonPropertyName("estado")]
        public string? Condition { get; set; }
    }

    public partial class MainWindow : Window
    {
        private static readonly HttpClient client = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };
        private string? _token;

        public MainWindow()
        {
            InitializeComponent();
            ShowConsoleView(">> Bienvenido al Panel de Control WPF.\n>> 1. Introduce tu usuario y contraseña manualmente.\n>> 2. Haz clic en 'Iniciar Sesión (JWT)'.");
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

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string user = TxtUser.Text;
                string pass = TxtPass.Password;

                if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
                {
                    MessageBox.Show("Por favor, rellena el usuario y la contraseña.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                ShowConsoleView($">> Intentando login con el usuario: {user}...");

                var loginData = new { Usuario = user, Password = pass };
                var response = await client.PostAsJsonAsync("api/auth/login", loginData);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    _token = result.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() : null;

                    TxtStatus.Text = " ● Autenticado (JWT)";
                    TxtStatus.Foreground = System.Windows.Media.Brushes.LightGreen;
                    TxtResults.Text = $">> ¡Login correcto!\n>> Token JWT obtenido y guardado en memoria de forma segura.";
                }
                else
                {
                    TxtResults.Text = $">> Error en el login (401/Credenciales incorrectas). Código: {(int)response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                TxtResults.Text = $">> Error de conexión con la API (¿Está encendida?):\n{ex.Message}";
            }
        }

        private async void BtnGetSmartphones_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_token))
            {
                MessageBox.Show("Debes iniciar sesión con usuario y contraseña primero.", "Aviso", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                ShowConsoleView(">> Descargando catálogo de móviles...");

                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                var response = await client.GetAsync("api/smartphones");

                if (response.IsSuccessStatusCode)
                {
                    var smartphones = await response.Content.ReadFromJsonAsync<List<SmartphoneModel>>();

                    if (smartphones != null && smartphones.Count > 0)
                    {
                        ItemsSmartphones.ItemsSource = smartphones;
                        ShowCatalogView(); // Mostramos las tarjetas
                    }
                    else
                    {
                        TxtResults.Text = ">> La API devolvió una lista vacía de smartphones.";
                    }
                }
                else
                {
                    TxtResults.Text = $">> Error al obtener el catálogo: {(int)response.StatusCode}";
                }
            }
            catch (Exception ex)
            {
                TxtResults.Text = $">> Excepción:\n{ex.Message}";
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
                ShowConsoleView($">> Consultando con Ollama: \"{pregunta}\"...\n>> Esperando respuesta (esto puede tardar unos segundos)...");

                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _token);

                // Mapeamos a la clase PreguntaRequest de tu AiController
                var aiRequest = new { Pregunta = pregunta };

                // Ruta exacta sacada de tu [Route("api/[controller]")] y [HttpPost("ask")]
                var response = await client.PostAsJsonAsync("api/ai/ask", aiRequest);

                if (response.IsSuccessStatusCode)
                {
                    // Tu controlador devuelve: Ok(new { respuesta = respuesta })
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    string respuestaAi = result.TryGetProperty("respuesta", out var resProp) ? resProp.GetString() ?? "" : "Sin respuesta.";

                    ShowConsoleView($">> Respuesta de la IA:\n\n{respuestaAi}");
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
    }
}