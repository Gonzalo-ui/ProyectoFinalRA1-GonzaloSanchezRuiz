using System.Data;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Backend.Core;

string dataDir = args.Length > 0 && Directory.Exists(args[0])
    ? args[0]
    : Directory.GetCurrentDirectory();

List<Smartphone> LoadSmartphones()
{
    var list = new List<Smartphone>();
    string xmlPath = Path.Combine(dataDir, "smartphones_dataset.xml");
    string csvPath = Path.Combine(dataDir, "Data", "smartphones.csv");

    if (File.Exists(xmlPath))
    {
        var ds = new DataSet();
        ds.ReadXml(xmlPath);
        if (ds.Tables.Contains("Smartphones"))
        {
            foreach (DataRow row in ds.Tables["Smartphones"]!.Rows)
            {
                list.Add(new Smartphone
                {
                    Id = Convert.ToInt32(row["Id"]),
                    Marca = row["Marca"].ToString() ?? "",
                    Modelo = row["Modelo"].ToString() ?? "",
                    Precio = Convert.ToDecimal(row["Precio"]),
                    Stock = Convert.ToInt32(row["Stock"]),
                    SistemaOperativo = row["SistemaOperativo"].ToString() ?? "",
                    Activo = Convert.ToBoolean(row["Activo"]),
                    Estado = row["Estado"].ToString() ?? ""
                });
            }
            return list;
        }
    }

    if (File.Exists(csvPath))
    {
        var lines = File.ReadAllLines(csvPath);
        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split(',');
            if (parts.Length >= 8)
            {
                list.Add(new Smartphone
                {
                    Id = int.Parse(parts[0]),
                    Marca = parts[1],
                    Modelo = parts[2],
                    Precio = decimal.Parse(parts[3], CultureInfo.InvariantCulture),
                    Stock = int.Parse(parts[4]),
                    SistemaOperativo = parts[5],
                    Activo = bool.Parse(parts[6]),
                    Estado = parts[7]
                });
            }
        }
    }

    return list;
}

using var reader = new StreamReader(Console.OpenStandardInput());
using var writer = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };

string? line;
while ((line = await reader.ReadLineAsync()) != null)
{
    if (string.IsNullOrWhiteSpace(line)) continue;

    JsonNode? request;
    try
    {
        request = JsonNode.Parse(line);
    }
    catch
    {
        continue;
    }

    string? method = request?["method"]?.GetValue<string>();
    JsonNode? idNode = request?["id"];

    // Las notificaciones MCP (sin id) no llevan respuesta
    if (idNode == null) continue;

    JsonNode? result = method switch
    {
        "initialize" => new JsonObject
        {
            ["protocolVersion"] = "2024-11-05",
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
            ["serverInfo"] = new JsonObject
            {
                ["name"] = "SmartphonesMcpServer",
                ["version"] = "1.0.0"
            }
        },

        "tools/list" => new JsonObject
        {
            ["tools"] = new JsonArray
            {
                new JsonObject { ["name"] = "get_all_smartphones", ["description"] = "Obtiene todo el catálogo de smartphones." },
                new JsonObject { ["name"] = "get_most_expensive", ["description"] = "Obtiene el smartphone más caro." },
                new JsonObject { ["name"] = "get_cheapest", ["description"] = "Obtiene el smartphone más barato." },
                new JsonObject { ["name"] = "get_inventory_summary", ["description"] = "Obtiene el resumen de inventario y stock total." },
                new JsonObject { ["name"] = "search_by_brand", ["description"] = "Filtra smartphones por marca." }
            }
        },

        "tools/call" => ExecuteTool(
            request?["params"]?["name"]?.GetValue<string>() ?? "",
            request?["params"]?["arguments"]?["brand"]?.GetValue<string>() ?? ""
        ),

        _ => new JsonObject { ["error"] = $"Método MCP no soportado: {method}" }
    };

    var response = new JsonObject
    {
        ["jsonrpc"] = "2.0",
        ["id"] = idNode.DeepClone(),
        ["result"] = result
    };

    await writer.WriteLineAsync(response.ToJsonString());
}

JsonNode ExecuteTool(string toolName, string brandArg)
{
    var phones = LoadSmartphones();
    string outputText;

    if (phones.Count == 0)
    {
        outputText = "El catálogo está vacío actualmente.";
    }
    else
    {
        outputText = toolName switch
        {
            "get_most_expensive" =>
                phones.OrderByDescending(p => p.Precio)
                      .Select(p => $"El móvil más caro es el {p.Marca} {p.Modelo} ({p.SistemaOperativo}) con un precio de {p.Precio} € (Stock: {p.Stock}, Estado: {p.Estado}).")
                      .First(),

            "get_cheapest" =>
                phones.OrderBy(p => p.Precio)
                      .Select(p => $"El móvil más barato es el {p.Marca} {p.Modelo} ({p.SistemaOperativo}) con un precio de {p.Precio} € (Stock: {p.Stock}, Estado: {p.Estado}).")
                      .First(),

            "get_inventory_summary" =>
                $"Resumen de inventario: hay {phones.Count} modelos registrados con un stock total de {phones.Sum(p => p.Stock)} unidades y un valor acumulado de {phones.Sum(p => p.Precio * p.Stock):F2} €.",

            "search_by_brand" =>
                BuildBrandResponse(phones, brandArg),

            _ => // get_all_smartphones
                string.Join("\n", phones.Select(p =>
                    $"- #{p.Id} {p.Marca} {p.Modelo} | SO: {p.SistemaOperativo} | Precio: {p.Precio} € | Stock: {p.Stock} | Estado: {p.Estado}"))
        };
    }

    return new JsonObject
    {
        ["content"] = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "text",
                ["text"] = outputText
            }
        }
    };
}

static string BuildBrandResponse(List<Smartphone> phones, string brand)
{
    var matches = phones
        .Where(p => p.Marca.Contains(brand, StringComparison.OrdinalIgnoreCase))
        .ToList();

    if (matches.Count == 0)
        return $"No se encontraron smartphones de la marca '{brand}'.";

    var lines = matches.Select(p => $"• {p.Marca} {p.Modelo}: {p.Precio} € (Stock: {p.Stock}, {p.Estado})");
    return $"Móviles disponibles de {brand} ({matches.Count}):\n" + string.Join("\n", lines);
}