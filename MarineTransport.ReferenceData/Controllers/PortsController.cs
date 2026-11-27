using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MarineTransport.ReferenceData.Data;
using MarineTransport.ReferenceData.Models;

namespace MarineTransport.ReferenceData.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PortsController : ControllerBase
{
    private readonly ReferenceDataContext _context;

    public PortsController(ReferenceDataContext context)
    {
        _context = context;
    }

    // GET: api/ports
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Port>>> GetPorts()
    {
        return await _context.Ports.ToListAsync();
    }

    // GET: api/ports/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Port>> GetPort(int id)
    {
        var port = await _context.Ports.FindAsync(id);

        if (port == null)
        {
            return NotFound();
        }

        return port;
    }

    // POST: api/ports
    [HttpPost]
    public async Task<ActionResult<Port>> PostPort(Port port)
    {
        _context.Ports.Add(port);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetPort),
            new { id = port.Id },
            port
        );
    }

    // PUT: api/ports/5
    [HttpPut("{id}")]
    public async Task<IActionResult> PutPort(int id, Port port)
    {
        if (id != port.Id)
        {
            return BadRequest();
        }

        var existingPort = await _context.Ports.FindAsync(id);

        if (existingPort == null)
        {
            return NotFound();
        }

        existingPort.Name = port.Name;
        existingPort.Country = port.Country;
        existingPort.City = port.City;
        existingPort.Code = port.Code;
        existingPort.IsActive = port.IsActive;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE: api/ports/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePort(int id)
    {
        var port = await _context.Ports.FindAsync(id);

        if (port == null)
        {
            return NotFound();
        }

        _context.Ports.Remove(port);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}