using Backend.Api.Data;
using Backend.Api.Repositories;
using Backend.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Backend.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SmartphonesController : ControllerBase
    {
        private readonly IDataRepository<Smartphone> _repository;
        private readonly AppConfigOptions _options;
        private readonly IServiceProvider _serviceProvider;

        public SmartphonesController(
            IDataRepository<Smartphone> repository,
            IOptions<AppConfigOptions> options,
            IServiceProvider serviceProvider)
        {
            _repository = repository;
            _options = options.Value;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("config")]
        public IActionResult GetConfig()
        {
            return Ok(new
            {
                persistenceMode = _options.PersistenceMode,
                routerMode = _options.RouterMode
            });
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _repository.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _repository.GetByIdAsync(id);
            if (item == null) return NotFound();
            return Ok(item);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(Smartphone smartphone)
        {
            await _repository.AddAsync(smartphone);
            return CreatedAtAction(nameof(GetById), new { id = smartphone.Id }, smartphone);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, Smartphone smartphone)
        {
            if (id != smartphone.Id) return BadRequest();
            await _repository.UpdateAsync(smartphone);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            await _repository.DeleteAsync(id);
            return NoContent();
        }

        [HttpPost("import")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ImportKaggle()
        {
            await _repository.ImportFromCsvAsync("Data/smartphones.csv");
            return Ok(new { message = $"Datos importados correctamente en modo {_options.PersistenceMode}" });
        }

        [HttpPost("import/{target}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ImportToTarget(string target)
        {
            const string csvPath = "Data/smartphones.csv";
            try
            {
                switch (target.ToLowerInvariant())
                {
                    case "dataset":
                    case "memory":
                        var dsRepo = _repository as DataSetRepository ?? new DataSetRepository();
                        await dsRepo.ImportFromCsvAsync(csvPath);
                        return Ok(new { message = "Dataset Kaggle importado correctamente a Memoria (DataSet XML)." });

                    case "mysql":
                        if (_repository is EfRepository efRepo)
                        {
                            await efRepo.ImportFromCsvAsync(csvPath);
                        }
                        else
                        {
                            var db = _serviceProvider.GetRequiredService<AppDbContext>();
                            var tempEf = new EfRepository(db);
                            await tempEf.ImportFromCsvAsync(csvPath);
                        }
                        return Ok(new { message = "Dataset Kaggle migrado e importado correctamente a MySQL (Entity Framework)." });

                    case "all":
                        var dsAll = _repository as DataSetRepository ?? new DataSetRepository();
                        await dsAll.ImportFromCsvAsync(csvPath);

                        if (_repository is EfRepository efAll)
                        {
                            await efAll.ImportFromCsvAsync(csvPath);
                        }
                        else
                        {
                            var dbAll = _serviceProvider.GetRequiredService<AppDbContext>();
                            await new EfRepository(dbAll).ImportFromCsvAsync(csvPath);
                        }
                        return Ok(new { message = "Dataset Kaggle importado tanto a Memoria (DataSet) como a MySQL." });

                    default:
                        return BadRequest("Destino no válido. Usa 'dataset', 'mysql' o 'all'.");
                }
            }
            catch (Exception ex)
            {
                return BadRequest($"Error al importar en '{target}': {ex.Message}");
            }
        }
    }
}