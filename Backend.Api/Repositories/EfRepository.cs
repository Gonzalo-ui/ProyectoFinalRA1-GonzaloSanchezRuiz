using System.Globalization;
using Backend.Api.Data;
using Backend.Core;
using Microsoft.EntityFrameworkCore;

namespace Backend.Api.Repositories
{
    public class EfRepository : IDataRepository<Smartphone>
    {
        private readonly AppDbContext _context;

        public EfRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<Smartphone>> GetAllAsync()
        {
            return await _context.Smartphones.AsNoTracking().ToListAsync();
        }

        public async Task<Smartphone?> GetByIdAsync(int id)
        {
            return await _context.Smartphones.FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task AddAsync(Smartphone entity)
        {
            entity.Id = 0; // MySQL autogenera el ID
            _context.Smartphones.Add(entity);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Smartphone entity)
        {
            _context.Smartphones.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var item = await _context.Smartphones.FirstOrDefaultAsync(s => s.Id == id);
            if (item != null)
            {
                _context.Smartphones.Remove(item);
                await _context.SaveChangesAsync();
            }
        }

        public async Task ImportFromCsvAsync(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException("No se encontró el CSV", filePath);
            var lines = await File.ReadAllLinesAsync(filePath);

            var existentes = await _context.Smartphones.ToListAsync();
            _context.Smartphones.RemoveRange(existentes);
            await _context.SaveChangesAsync();

            var nuevos = new List<Smartphone>();
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(',');
                if (parts.Length >= 8)
                {
                    nuevos.Add(new Smartphone
                    {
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

            await _context.Smartphones.AddRangeAsync(nuevos);
            await _context.SaveChangesAsync();
        }
    }
}