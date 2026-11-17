using System.Text.Json;
using Backend.Core;

namespace Backend.Api.Repositories
{
    public class MemoryRepository : IDataRepository<Smartphone>
    {
        private readonly string _filePath = "smartphones_memory.json";
        private List<Smartphone> _data = new();

        public MemoryRepository()
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                _data = JsonSerializer.Deserialize<List<Smartphone>>(json) ?? new List<Smartphone>();
            }
        }

        private async Task SaveChangesAsync()
        {
            var json = JsonSerializer.Serialize(_data, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_filePath, json);
        }

        public Task<IEnumerable<Smartphone>> GetAllAsync() => Task.FromResult(_data.AsEnumerable());

        public Task<Smartphone?> GetByIdAsync(int id) => Task.FromResult(_data.FirstOrDefault(s => s.Id == id));

        public async Task AddAsync(Smartphone entity)
        {
            entity.Id = _data.Any() ? _data.Max(s => s.Id) + 1 : 1;
            _data.Add(entity);
            await SaveChangesAsync();
        }

        public async Task UpdateAsync(Smartphone entity)
        {
            var index = _data.FindIndex(s => s.Id == entity.Id);
            if (index != -1)
            {
                _data[index] = entity;
                await SaveChangesAsync();
            }
        }

        public async Task DeleteAsync(int id)
        {
            var item = _data.FirstOrDefault(s => s.Id == id);
            if (item != null)
            {
                _data.Remove(item);
                await SaveChangesAsync();
            }
        }

        public async Task ImportFromCsvAsync(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException("No se encontró el CSV", filePath);
            var lines = await File.ReadAllLinesAsync(filePath);
            _data.Clear();

            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(',');
                // Cambiado a 8 para que acepte la nueva columna Estado
                if (parts.Length >= 8)
                {
                    _data.Add(new Smartphone
                    {
                        Id = int.Parse(parts[0]),
                        Marca = parts[1],
                        Modelo = parts[2],
                        Precio = decimal.Parse(parts[3], System.Globalization.CultureInfo.InvariantCulture),
                        Stock = int.Parse(parts[4]),
                        SistemaOperativo = parts[5],
                        Activo = bool.Parse(parts[6]),
                        Estado = parts[7] // Aquí mapeamos el estado del CSV
                    });
                }
            }
            await SaveChangesAsync();
        }
    }
}