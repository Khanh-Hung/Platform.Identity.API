using Platform.Domain.Common;

namespace Platform.Identity.API.Domain
{
    public class User : AggregateRoot
    {
        public Guid IdentityId { get; private set; } = default;
        public string UserName { get; private set; } = null!;
        public string Email { get; private set; } = null!;
        public string? FirstName { get; private set; }
        public string? LastName { get; private set; }
        public string? Bio { get; private set; }

        private User() { }

        public static User Create(Guid identityId, string userName, string email, string? firstName = null, string? lastName = null)
        {
            var user = new User
            {
                IdentityId = identityId,
                UserName = userName,
                Email = email,
                FirstName = NormalizeName(firstName),
                LastName = NormalizeName(lastName)
            };
            return user;
        }

        public void SyncIdentity(string userName, string email)
        {
            UserName = userName;
            Email = email;
        }

        public void SyncIdentity(string userName, string email, string? firstName, string? lastName)
        {
            SyncIdentity(userName, email);
            FirstName = NormalizeName(firstName);
            LastName = NormalizeName(lastName);
        }

        public void UpdateProfile(string? bio)
        {
            Bio = bio;
        }

        public static User Load(
            Guid id,
            Guid identityId,
            string userName,
            string email,
            string? firstName = null,
            string? lastName = null,
            string? bio = null)
        {
            return new User
            {
                Id = id,
                IdentityId = identityId,
                UserName = userName,
                Email = email,
                FirstName = NormalizeName(firstName),
                LastName = NormalizeName(lastName),
                Bio = bio
            };
        }

        private static string? NormalizeName(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
