using Platform.Domain.Common;

namespace Platform.Identity.API.Domain
{
    public sealed class UserProfile : Entity
    {
        public Guid UserId { get; private set; }
        public string? DisplayName { get; private set; }
        public string? Bio { get; private set; }
        public string? Location { get; private set; }
        public string? Gender { get; private set; }
        public DateOnly? DateOfBirth { get; private set; }
        public string? PhoneNumber { get; private set; }

        private UserProfile()
        {
        }

        public UserProfile(
            Guid userId,
            string? displayName,
            string? bio,
            string? location,
            string? gender,
            DateOnly? dateOfBirth,
            string? phoneNumber)
        {
            UserId = userId;
            Update(displayName, bio, location, gender, dateOfBirth, phoneNumber);
        }

        public static UserProfile Load(
            Guid id,
            Guid userId,
            string? displayName,
            string? bio,
            string? location,
            string? gender,
            DateOnly? dateOfBirth,
            string? phoneNumber)
        {
            return new UserProfile
            {
                Id = id,
                UserId = userId,
                DisplayName = Normalize(displayName),
                Bio = Normalize(bio),
                Location = Normalize(location),
                Gender = Normalize(gender),
                DateOfBirth = dateOfBirth,
                PhoneNumber = Normalize(phoneNumber)
            };
        }

        public void Update(
            string? displayName,
            string? bio,
            string? location,
            string? gender,
            DateOnly? dateOfBirth,
            string? phoneNumber)
        {
            DisplayName = Normalize(displayName);
            Bio = Normalize(bio);
            Location = Normalize(location);
            Gender = Normalize(gender);
            DateOfBirth = dateOfBirth;
            PhoneNumber = Normalize(phoneNumber);
        }

        private static string? Normalize(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
