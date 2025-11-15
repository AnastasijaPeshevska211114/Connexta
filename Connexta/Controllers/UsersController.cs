using Connexta.Controllers.Base;
using Connexta.Data;
using Connexta.Data.Helpers.Constants;
using Connexta.Data.Models;
using Connexta.Data.Services;
using Connexta.ViewModels.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Connexta.Controllers
{
    [Authorize(Roles = AppRoles.User)]
    public class UsersController : BaseController
    {
        private readonly IUsersService _usersService;
        private readonly UserManager<User> _userManager;
        private readonly AppDbContext _context;

        public UsersController(
            IUsersService usersService,
            UserManager<User> userManager,
            AppDbContext context)
        {
            _usersService = usersService;
            _userManager = userManager;
            _context = context;
        }

        public IActionResult Index() => View();

        [HttpGet]
        public async Task<IActionResult> Details(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            if (user == null) return NotFound();

            var userPosts = await _usersService.GetUserPosts(userId);

            var vm = new GetUserProfileVM
            {
                User = user,
                Posts = userPosts
            };

            return View(vm); 
        }

        [HttpGet]
        public async Task<IActionResult> UserPosts(int userId)
        {
            
            var posts = await _context.Posts
                .AsNoTracking()
                .Where(p => p.UserId == userId && !p.IsDeleted && p.NrOfReports < 5)
                .Include(p => p.User)
                .Include(p => p.Likes)
                .Include(p => p.Favorites)
                .Include(p => p.Comments).ThenInclude(c => c.User)
                .OrderByDescending(p => p.DateCreated)
                .ToListAsync();

            return View(posts); 
        }
    }
}
