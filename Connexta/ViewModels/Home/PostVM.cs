using System.ComponentModel.DataAnnotations;

namespace Connexta.ViewModels.Home
{
    public class PostVM
    {
        public string? Content { get; set; }
        public IFormFile? Image { get; set; }
        public string? Address { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        [EmailAddress]
        [StringLength(150)]
        public string? ContactEmail { get; set; }

        [StringLength(50)]
        public string? ContactPhone { get; set; }
    }
}
