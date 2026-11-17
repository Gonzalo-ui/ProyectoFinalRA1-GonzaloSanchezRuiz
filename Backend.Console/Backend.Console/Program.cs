using System.Net.Http.Json;
using System.Text.Json;

using var client = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };

string token = string.Empty;

while (true)
{
    Console.Clear();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("========================================");
    Console.WriteLine("   CLIENTE DE CONSOLA - SMARTPHONES     ");
    Console.WriteLine("========================================");
    Console.ResetColor();
    Console.WriteLine("1. Iniciar sesión (Login como admin)");
    Console.WriteLine("2. Ver lista de móviles (Requiere Login)");
    Console.WriteLine("3. Preguntar a la IA local (Requiere Login)");
    Console.WriteLine("4. Salir");
    Console.Write("\nElige una opción: ");

    var opcion = Console.ReadLine();

    if (opcion == "1")
    {
        Console.WriteLine("\n--- LOGIN ---");
        var loginData = new { usuario = "admin", password = "admin123" };
        var response = await client.PostAsJsonAsync("api/Auth/login", loginData);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<JsonElement>();
            token = result.GetProperty("token").GetString() ?? string.Empty;
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n¡Login correcto! Token guardado en memoria.");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nError en el login. Credenciales incorrectas.");
            Console.ResetColor();
        }
        Console.WriteLine("\nPulsa cualquier tecla para continuar...");
        Console.ReadKey();
    }
    else if (opcion == "2")
    {
        if (string.IsNullOrEmpty(token))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n¡Primero tienes que hacer login (Opción 1)!");
            Console.ResetColor();
        }
        else
        {
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await client.GetAsync("api/Smartphones");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("\n--- CATÁLOGO DE MÓVILES ---");
                Console.WriteLine(content);
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine($"\nError al obtener datos: {response.StatusCode}");
            }
        }
        Console.WriteLine("\nPulsa cualquier tecla para continuar...");
        Console.ReadKey();
    }
    else if (opcion == "3")
    {
        if (string.IsNullOrEmpty(token))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n¡Primero tienes que hacer login (Opción 1)!");
            Console.ResetColor();
        }
        else
        {
            Console.Write("\n¿Qué le quieres preguntar a la IA?: ");
            var preguntaUsuario = Console.ReadLine();

            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var aiData = new { pregunta = preguntaUsuario };

            Console.WriteLine("\nPensando respuesta local con Llama 3...");
            var response = await client.PostAsJsonAsync("api/Ai/ask", aiData);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                var respuestaIa = result.GetProperty("respuesta").GetString();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.WriteLine($"\nRespuesta de la IA:\n{respuestaIa}");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine("\nError al contactar con el servicio de IA.");
            }
        }
        Console.WriteLine("\nPulsa cualquier tecla para continuar...");
        Console.ReadKey();
    }
    else if (opcion == "4")
    {
        break;
    }
}