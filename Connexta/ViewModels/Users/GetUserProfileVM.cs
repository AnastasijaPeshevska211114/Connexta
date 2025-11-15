using Connexta.Data.Models;

namespace Connexta.ViewModels.Users
{
    public class GetUserProfileVM
    {
        public User User { get; set; } 
        public List<Post> Posts { get; set; }

    }
}
