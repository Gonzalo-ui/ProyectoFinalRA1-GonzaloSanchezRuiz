using System.Globalization;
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
    Console.WriteLine("3. Ver catálogo de móviles (GET)");
    Console.WriteLine("4. Crear móvil (POST - Admin)");
    Console.WriteLine("5. Actualizar móvil (PUT - Admin)");
    Console.WriteLine("6. Eliminar móvil (DELETE - Admin)");
    Console.WriteLine("7. Importar dataset Kaggle CSV (Admin)");
    Console.WriteLine("8. Consultar a la IA (MCP / Ollama)");
    Console.WriteLine("9. Cerrar sesión");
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
            catch (Exception ex) { Console.WriteLine($"Error de conexión: {ex.Message}"); }
            break;

        case "2":
            Console.Write("Nuevo usuario: ");
            var regUser = Console.ReadLine()?.Trim() ?? "";
            Console.Write("Contraseña: ");
            var regPass = Console.ReadLine() ?? "";

            try
            {
                var res = await client.PostAsJsonAsync("api/auth/register", new { Usuario = regUser, Password = regPass });
                Console.WriteLine(res.IsSuccessStatusCode
                    ? "Usuario registrado correctamente."
                    : $"Error: {await res.Content.ReadAsStringAsync()}");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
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
                else Console.WriteLine($"Error: {(int)res.StatusCode}");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "4":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            try
            {
                Console.Write("Marca: "); var marca = Console.ReadLine() ?? "";
                Console.Write("Modelo: "); var modelo = Console.ReadLine() ?? "";
                Console.Write("Precio: "); decimal.TryParse(Console.ReadLine()?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var precio);
                Console.Write("Stock: "); int.TryParse(Console.ReadLine(), out var stock);
                Console.Write("Sistema Operativo (Android/iOS): "); var so = Console.ReadLine() ?? "Android";
                Console.Write("Estado (Nuevo/Casi nuevo/Usado/Deplorable): "); var estado = Console.ReadLine() ?? "Nuevo";

                var nuevo = new { Marca = marca, Modelo = modelo, Precio = precio, Stock = stock, SistemaOperativo = so, Activo = true, Estado = estado };
                var res = await client.PostAsJsonAsync("api/smartphones", nuevo);
                Console.WriteLine(res.IsSuccessStatusCode ? "Móvil creado correctamente." : $"Error ({(int)res.StatusCode}): ¿Tienes rol Admin?");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "5":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            try
            {
                Console.Write("ID del móvil a actualizar: ");
                if (!int.TryParse(Console.ReadLine(), out var id)) { Console.WriteLine("ID inválido."); break; }

                Console.Write("Nueva Marca: "); var marca = Console.ReadLine() ?? "";
                Console.Write("Nuevo Modelo: "); var modelo = Console.ReadLine() ?? "";
                Console.Write("Nuevo Precio: "); decimal.TryParse(Console.ReadLine()?.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var precio);
                Console.Write("Nuevo Stock: "); int.TryParse(Console.ReadLine(), out var stock);
                Console.Write("Sistema Operativo: "); var so = Console.ReadLine() ?? "Android";
                Console.Write("Estado: "); var estado = Console.ReadLine() ?? "Nuevo";

                var editado = new { Id = id, Marca = marca, Modelo = modelo, Precio = precio, Stock = stock, SistemaOperativo = so, Activo = true, Estado = estado };
                var res = await client.PutAsJsonAsync($"api/smartphones/{id}", editado);
                Console.WriteLine(res.IsSuccessStatusCode ? "Móvil actualizado correctamente." : $"Error ({(int)res.StatusCode}): ¿Tienes rol Admin?");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "6":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            try
            {
                Console.Write("ID del móvil a eliminar: ");
                if (!int.TryParse(Console.ReadLine(), out var id)) { Console.WriteLine("ID inválido."); break; }

                var res = await client.DeleteAsync($"api/smartphones/{id}");
                Console.WriteLine(res.IsSuccessStatusCode ? "Móvil eliminado." : $"Error ({(int)res.StatusCode}): ¿Tienes rol Admin?");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "7":
            if (token == null) { Console.WriteLine("Debes iniciar sesión primero."); break; }
            try
            {
                var res = await client.PostAsync("api/smartphones/import", null);
                Console.WriteLine(res.IsSuccessStatusCode
                    ? "Dataset Kaggle importado correctamente."
                    : $"Error ({(int)res.StatusCode}): {await res.Content.ReadAsStringAsync()}");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "8":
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
                else Console.WriteLine($"Error de la IA: {(int)res.StatusCode}");
            }
            catch (Exception ex) { Console.WriteLine($"Error: {ex.Message}"); }
            break;

        case "9":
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