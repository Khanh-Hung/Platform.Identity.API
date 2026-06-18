using Platform.Domain.Common;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Platform.Identity.API.Infrastructure.Persistence.Models
{
    [Table("Users")] 
    public class UserModel : Entity
    {
        public UserModel()
        {
        }

        public UserModel(Guid id) : base(id)
        {
        }

        [Required]
        public Guid IdentityId { get; set; } 
        public string UserName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public UserProfileModel? Profile { get; set; }
        public List<UserMediaModel> Medias { get; set; } = [];
    }
}
