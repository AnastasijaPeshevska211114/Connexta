using System.ComponentModel.DataAnnotations;

namespace Connexta.ViewModels.Authentication
{
    public class ForgotPasswordVM
    {
        [Required, EmailAddress]
        public string Email { get; set; } = default!;
    }
}

