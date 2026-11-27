
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.Voyages.Data;
using MarineTransport.Voyages.Models;

namespace MarineTransport.Voyages.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TransportOperationsController : ControllerBase
{
    private readonly VoyagesContext _context;

    public TransportOperationsController(VoyagesContext context)
    {
        _context = context;
    }

    // Получение всех транспортных операций
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TransportOperation>>> GetOperations()
    {
        return await _context.TransportOperations.ToListAsync();
    }

    // Получение операции по ID
    [HttpGet("{id}")]
    public async Task<ActionResult<TransportOperation>> GetOperation(int id)
    {
        var operation = await _context.TransportOperations.FindAsync(id);

        if (operation == null)
        {
            return NotFound();
        }

        return operation;
    }

    // Добавление новой операции
    [HttpPost]
    public async Task<ActionResult<TransportOperation>> CreateOperation(
        TransportOperation operation)
    {
        _context.TransportOperations.Add(operation);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetOperation),
            new { id = operation.Id },
            operation);
    }

    // Изменение операции
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateOperation(
        int id,
        TransportOperation operation)
    {
        if (id != operation.Id)
        {
            return BadRequest();
        }

        _context.Entry(operation).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.TransportOperations.AnyAsync(o => o.Id == id))
            {
                return NotFound();
            }

            throw;
        }

        return NoContent();
    }

    // Удаление операции
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteOperation(int id)
    {
        var operation = await _context.TransportOperations.FindAsync(id);

        if (operation == null)
        {
            return NotFound();
        }

        _context.TransportOperations.Remove(operation);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
