namespace Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage
{
    public sealed class SetUserImageRequest
    {
        public string BlobName { get; init; } = null!;
        public string ContainerName { get; init; } = null!;
        public string FileName { get; init; } = null!;
        public string ContentType { get; init; } = null!;
        public long Size { get; init; }
        public string AltText { get; init; } = null!;
        public string Url { get; init; } = null!;
    }
}
