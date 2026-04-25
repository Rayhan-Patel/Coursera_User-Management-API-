using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Models
{
    public class User
    {
        [ReadOnly(true)]
        public int Id { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        [StringLength(100, ErrorMessage = "Name cannot exceed 100 characters.")]
        public string Name { get; set; } = default!;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "A valid email address is required.")]
        public string Email { get; set; } = default!;

        [RegularExpression("^(Admin|User)$", ErrorMessage = "AccessLevel must be Admin or User.")]
        public string AccessLevel { get; set; } = "User";
    }
}