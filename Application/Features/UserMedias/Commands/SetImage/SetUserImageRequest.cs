namespace Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage;

public sealed class SetUserImageRequest
{
    public string BlobName { get; init; } = null!;
    public string ContainerName { get; init; } = null!;
    public string FileName { get; init; } = null!;
    public string ContentType { get; init; } = null!;
    public long Size { get; init; }
    public string AltText { get; init; } = null!;
    public string Url { get; init; } = null!;
    public string? OriginalBlobName { get; init; }
    public string? OriginalUrl { get; init; }
    public double? CropZoom { get; init; }
    public double? CropX { get; init; }
    public double? CropY { get; init; }
}
