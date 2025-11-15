using System.ComponentModel.DataAnnotations;

namespace Connexta.ViewModels.Authentication
{
    public class ResetPasswordVM
    {
        [Required, EmailAddress]
        public string Email { get; set; } = default!;

        public string? Token { get; set; }

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = default!;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = default!;
    }
}
