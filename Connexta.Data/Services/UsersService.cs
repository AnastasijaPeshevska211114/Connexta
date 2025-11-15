using Connexta.Data.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Connexta.Data.Services
{
    public class UsersService : IUsersService
    {
        private readonly AppDbContext _appDbCcontext;

        public UsersService(AppDbContext appDbCcontext)
        {
            _appDbCcontext = appDbCcontext;
        }
        public async Task<User> GetUser(int loggedInUserId)
        {
            return await _appDbCcontext.Users.FirstOrDefaultAsync(n => n.Id == loggedInUserId) ?? new User();
        }

        public async Task UpdateUserProfilePicture(int loggedInUserId, string profilePictureUrl)
        {
            var userDb = await _appDbCcontext.Users.FirstOrDefaultAsync(n => n.Id == loggedInUserId);

            if(loggedInUserId != null)
            {
                userDb.ProfilePictureUrl = profilePictureUrl;
                _appDbCcontext.Users.Update(userDb);
                await _appDbCcontext.SaveChangesAsync();
            }
        }

        public async Task<List<Post>> GetUserPosts(int userId)
        {
            var allPosts = await _appDbCcontext.Posts
                            .Where(n => n.UserId == userId && n.Reports.Count < 5 && !n.IsDeleted)
                            .Include(n => n.User)
                            .Include(n => n.Likes)
                            .Include(n => n.Favorites)
                            .Include(n => n.Comments).ThenInclude(n => n.User)
                            .Include(n => n.Reports)
                            .OrderByDescending(n => n.DateCreated)
                            .ToListAsync();

            return allPosts;
        }
    }
}
