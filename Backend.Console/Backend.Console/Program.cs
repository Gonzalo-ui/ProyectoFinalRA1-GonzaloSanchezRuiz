using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

var client = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };
string? token = null;
string? currentUser = null;
string? currentRole = null;

Console.WriteLine("=========================================");
Console.WriteLine("   CLIENTE DE CONSOLA - SMARTPHONES AI   ");
Console.WriteLine("=========================================");

while (true)
{
    Console.WriteLine();
    Console.WriteLine(token == null
        ? "[Estado: Desconectado]"
        : $"[Estado: Conectado como {currentUser} ({currentRole})]");

    Console.WriteLine("1. Iniciar sesión");
    Console.WriteLine("2. Registrar nuevo usuario");
    Console.WriteLine("3. Ver catálogo de móviles");
    Console.WriteLine("4. Consultar a la IA (Ollama)");
    Console.WriteLine("5. Cerrar sesión");
    Console.WriteLine("0. Salir");
    Console.Write("Elige una opción: ");

    var opcion = Console.ReadLine()?.Trim();
    Console.WriteLine();

    switch (opcion)
    {
        case "1":
            Console.Write("Usuario: ");
            var loginUser = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Contraseña: ");
            var loginPass = Console.ReadLine() ?? "";

            try
            {
                var res = await client.PostAsJsonAsync("api/auth/login", new { Usuario = loginUser, Password = loginPass });
                if (res.IsSuccessStatusCode)
                {
                    var data = await res.Content.ReadFromJsonAsync<JsonElement>();
                    token = data.GetProperty("token").GetString();
                    currentRole = data.TryGetProperty("role", out var r) ? r.GetString() : "User";
                    currentUser = loginUser;
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    Console.WriteLine($"Login correcto. Bienvenido {currentUser} ({currentRole}).");
                }
                else
                {
                    Console.WriteLine($"Error en el login ({(int)res.StatusCode}): Credenciales incorrectas.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error de conexión con la API: {ex.Message}");
            }
            break;

        case "2":
            Console.Write("Nuevo usuario: ");
            var regUser = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Contraseña: ");
            var regPass = Console.ReadLine() ?? "";

            try
            {
                var res = await client.PostAsJsonAsync("api/auth/register", new { Usuario = regUser, Password = regPass });
                if (res.IsSuccessStatusCode)
                {
                    Console.WriteLine("Usuario registrado correctamente. Ya puedes iniciar sesión.");
                }
                else
                {
                    var err = await res.Content.ReadAsStringAsync();
                    Console.WriteLine($"No se pudo registrar: {err}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error de conexión: {ex.Message}");
            }
            break;

        case "3":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            try
            {
                var res = await client.GetAsync("api/smartphones");
                if (res.IsSuccessStatusCode)
                {
                    var mobiles = await res.Content.ReadFromJsonAsync<JsonElement>();
                    foreach (var m in mobiles.EnumerateArray())
                    {
                        var id = m.GetProperty("id").GetInt32();
                        var marca = m.GetProperty("marca").GetString();
                        var modelo = m.GetProperty("modelo").GetString();
                        var precio = m.GetProperty("precio").GetDecimal();
                        var stock = m.GetProperty("stock").GetInt32();
                        var estado = m.TryGetProperty("estado", out var e) ? e.GetString() : "-";
                        Console.WriteLine($"#{id} | {marca} {modelo} | {precio}€ | Stock: {stock} | Estado: {estado}");
                    }
                }
                else
                {
                    Console.WriteLine($"Error al obtener catálogo: {(int)res.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            break;

        case "4":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            Console.Write("Pregunta para la IA: ");
            var pregunta = Console.ReadLine() ?? "";
            Console.WriteLine("Consultando a Ollama...");

            try
            {
                var res = await client.PostAsJsonAsync("api/ai/ask", new { Pregunta = pregunta });
                if (res.IsSuccessStatusCode)
                {
                    var data = await res.Content.ReadFromJsonAsync<JsonElement>();
                    Console.WriteLine("\nRespuesta de la IA:\n" + data.GetProperty("respuesta").GetString());
                }
                else
                {
                    Console.WriteLine($"Error de la IA: {(int)res.StatusCode}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }
            break;

        case "5":
            token = null;
            currentUser = null;
            currentRole = null;
            client.DefaultRequestHeaders.Authorization = null;
            Console.WriteLine("Sesión cerrada.");
            break;

        case "0":
            return;

        default:
            Console.WriteLine("Opción no válida.");
            break;
    }
}