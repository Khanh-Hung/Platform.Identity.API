using FluentValidation;
using Platform.Identity.API.Domain.Enums;
using System;

namespace Platform.Identity.API.Application.Features.UserMedias.Commands.SetImage
{
    public sealed class SetUserImageValidator : AbstractValidator<SetUserImageCommand>
    {
        public SetUserImageValidator()
        {
            RuleFor(x => x.Type)
                .Must(type => Enum.TryParse<UserMediaType>(type, true, out UserMediaType result))
                .WithMessage("User image type must be avatar.");

            RuleFor(x => x.Request)
                .NotNull()
                .WithMessage("Request body is required.");

            RuleFor(x => x.Request.BlobName)
                .NotEmpty()
                .WithMessage("Blob name is required.");

            RuleFor(x => x.Request.ContainerName)
                .NotEmpty()
                .WithMessage("Container name is required.");

            RuleFor(x => x.Request.FileName)
                .NotEmpty()
                .WithMessage("File name is required.");

            RuleFor(x => x.Request.ContentType)
                .NotEmpty()
                .WithMessage("Content type is required.");

            RuleFor(x => x.Request.Url)
                .NotEmpty()
                .WithMessage("Url is required.");
        }
    }
}
