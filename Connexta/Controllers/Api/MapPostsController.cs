using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Connexta.Data;
using System.Linq;
using System.Threading.Tasks;

[ApiController]
[Route("api/[controller]")]
public class MapPostsController : ControllerBase
{
    private readonly AppDbContext _context;
    public MapPostsController(AppDbContext context) => _context = context;

    [HttpGet("")]
    public async Task<IActionResult> GetMarkers()
    {
        var markers = await _context.Posts
            .AsNoTracking()
            .Where(p => p.Latitude.HasValue && p.Longitude.HasValue)
            .Include(p => p.User)
            .Select(p => new {
                PostId = p.Id,
                UserId = p.UserId,
                UserName = p.User.FullName,
                ProfileImageUrl = p.User.ProfilePictureUrl, 
                Lat = p.Latitude,
                Lng = p.Longitude
            })
            .ToListAsync();

        return Ok(markers);
    }
}

