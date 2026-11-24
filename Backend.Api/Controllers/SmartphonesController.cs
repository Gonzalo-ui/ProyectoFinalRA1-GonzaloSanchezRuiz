using Backend.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class SmartphonesController : ControllerBase
    {
        private readonly IDataRepository<Smartphone> _repository;

        public SmartphonesController(IDataRepository<Smartphone> repository)
        {
            _repository = repository;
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
            return Ok(new { message = "Datos importados correctamente" });
        }
    }
}