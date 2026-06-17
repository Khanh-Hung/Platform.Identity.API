namespace Platform.Identity.API.Application.Features.UserMedias.Responses
{
    public sealed class UserMediaResponse
    {
        public string Type { get; init; } = null!;
        public string FileName { get; init; } = null!;
        public string ContentType { get; init; } = null!;
        public long Size { get; init; }
        public string AltText { get; init; } = null!;
        public string? Url { get; init; }
    }
}
