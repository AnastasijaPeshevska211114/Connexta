using Connexta.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Connexta.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MapController : Controller
    {
        private readonly AppDbContext _context;

        public MapController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("MapPosts")]
        public async Task<IActionResult> GetMapPosts()
        {
            var posts = await _context.Posts
                .Include(p => p.User)
                .Where(p => p.Latitude != null 
                         && p.Longitude != null 
                         && !p.IsDeleted        
                         && !p.IsPrivate)       
                .Select(p => new
                {
                    userId = p.UserId,
                    userName = p.User.FullName,
                    profileImageUrl = string.IsNullOrWhiteSpace(p.User.ProfilePictureUrl)
                        ? "/images/avatar/user.png"
                        : "/" + p.User.ProfilePictureUrl.TrimStart('/'),
                    lat = p.Latitude,
                    lng = p.Longitude
                })
                .ToListAsync();

            return Json(posts);
        }

        [HttpGet("/Map")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
