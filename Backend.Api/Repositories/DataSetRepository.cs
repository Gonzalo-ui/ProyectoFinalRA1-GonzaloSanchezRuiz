using System.Data;
using System.Globalization;
using Backend.Core;

namespace Backend.Api.Repositories
{
    public class DataSetRepository : IDataRepository<Smartphone>
    {
        private readonly string _xmlPath = "smartphones_dataset.xml";
        private readonly DataSet _dataSet = new("SmartphonesDB");
        private DataTable _table;

        public DataSetRepository()
        {
            _table = CreateSchema();
            _dataSet.Tables.Add(_table);

            if (File.Exists(_xmlPath))
            {
                _dataSet.Clear();
                _dataSet.ReadXml(_xmlPath);
                _table = _dataSet.Tables["Smartphones"]!;
            }
            else if (File.Exists("Data/smartphones.csv"))
            {
                ImportFromCsvAsync("Data/smartphones.csv").GetAwaiter().GetResult();
            }
        }

        private static DataTable CreateSchema()
        {
            var table = new DataTable("Smartphones");
            table.Columns.Add("Id", typeof(int));
            table.Columns.Add("Marca", typeof(string));
            table.Columns.Add("Modelo", typeof(string));
            table.Columns.Add("Precio", typeof(decimal));
            table.Columns.Add("Stock", typeof(int));
            table.Columns.Add("SistemaOperativo", typeof(string));
            table.Columns.Add("Activo", typeof(bool));
            table.Columns.Add("Estado", typeof(string));
            return table;
        }

        private void SaveChanges() => _dataSet.WriteXml(_xmlPath, XmlWriteMode.WriteSchema);

        private static Smartphone MapRow(DataRow row) => new()
        {
            Id = Convert.ToInt32(row["Id"]),
            Marca = row["Marca"].ToString() ?? "",
            Modelo = row["Modelo"].ToString() ?? "",
            Precio = Convert.ToDecimal(row["Precio"]),
            Stock = Convert.ToInt32(row["Stock"]),
            SistemaOperativo = row["SistemaOperativo"].ToString() ?? "",
            Activo = Convert.ToBoolean(row["Activo"]),
            Estado = row["Estado"].ToString() ?? ""
        };

        public Task<IEnumerable<Smartphone>> GetAllAsync()
        {
            var list = _table.AsEnumerable().Select(MapRow).ToList();
            return Task.FromResult<IEnumerable<Smartphone>>(list);
        }

        public Task<Smartphone?> GetByIdAsync(int id)
        {
            var row = _table.AsEnumerable().FirstOrDefault(r => r.Field<int>("Id") == id);
            return Task.FromResult(row == null ? null : MapRow(row));
        }

        public Task AddAsync(Smartphone entity)
        {
            int nextId = _table.AsEnumerable().Any()
                ? _table.AsEnumerable().Max(r => r.Field<int>("Id")) + 1
                : 1;
            entity.Id = nextId;

            _table.Rows.Add(entity.Id, entity.Marca, entity.Modelo, entity.Precio,
                entity.Stock, entity.SistemaOperativo, entity.Activo, entity.Estado);
            SaveChanges();
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Smartphone entity)
        {
            var row = _table.AsEnumerable().FirstOrDefault(r => r.Field<int>("Id") == entity.Id);
            if (row != null)
            {
                row["Marca"] = entity.Marca;
                row["Modelo"] = entity.Modelo;
                row["Precio"] = entity.Precio;
                row["Stock"] = entity.Stock;
                row["SistemaOperativo"] = entity.SistemaOperativo;
                row["Activo"] = entity.Activo;
                row["Estado"] = entity.Estado;
                SaveChanges();
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            var row = _table.AsEnumerable().FirstOrDefault(r => r.Field<int>("Id") == id);
            if (row != null)
            {
                _table.Rows.Remove(row);
                SaveChanges();
            }
            return Task.CompletedTask;
        }

        public async Task ImportFromCsvAsync(string filePath)
        {
            if (!File.Exists(filePath)) throw new FileNotFoundException("No se encontró el CSV", filePath);
            var lines = await File.ReadAllLinesAsync(filePath);
            _table.Rows.Clear();

            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(',');
                if (parts.Length >= 8)
                {
                    _table.Rows.Add(
                        int.Parse(parts[0]),
                        parts[1],
                        parts[2],
                        decimal.Parse(parts[3], CultureInfo.InvariantCulture),
                        int.Parse(parts[4]),
                        parts[5],
                        bool.Parse(parts[6]),
                        parts[7]
                    );
                }
            }
            SaveChanges();
        }
    }
}