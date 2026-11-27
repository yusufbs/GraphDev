using FluentValidation;
using GraphDev.Application.DTOs;

namespace GraphDev.Application.Validators;

public class CreateEndpointRequestValidator : AbstractValidator<CreateEndpointRequest>
{
    private static readonly HashSet<string> ValidHttpMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD", "OPTIONS"
    };

    public CreateEndpointRequestValidator()
    {
        RuleFor(x => x.Path)
            .NotEmpty().WithMessage("Endpoint path is required.")
            .MaximumLength(500).WithMessage("Endpoint path must not exceed 500 characters.")
            .Must(path => path.StartsWith('/')).WithMessage("Path must start with a leading slash ('/').");

        RuleFor(x => x.HttpMethod)
            .NotEmpty().WithMessage("HTTP method is required.")
            .Must(m => ValidHttpMethods.Contains(m))
            .WithMessage(m => $"HTTP method '{m.HttpMethod}' is invalid. Allowed: GET, POST, PUT, PATCH, DELETE, HEAD, OPTIONS.");
    }
}

public class CreateServiceRequestValidator : AbstractValidator<CreateServiceRequest>
{
    public CreateServiceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Service name is required.")
            .MaximumLength(150).WithMessage("Service name must not exceed 150 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description must not exceed 1000 characters.");

        RuleFor(x => x.OwnerTeam)
            .NotEmpty().WithMessage("Owner team is required.")
            .MaximumLength(100).WithMessage("Owner team must not exceed 100 characters.");

        RuleFor(x => x.LanguageOrFramework)
            .NotEmpty().WithMessage("Language/Framework is required.")
            .MaximumLength(100).WithMessage("Language/Framework must not exceed 100 characters.");

        RuleFor(x => x.Environment)
            .IsInEnum().WithMessage("Environment is invalid.");

        RuleForEach(x => x.Endpoints)
            .SetValidator(new CreateEndpointRequestValidator())
            .When(x => x.Endpoints != null && x.Endpoints.Count > 0);
    }
}

public class CreateDependencyRequestValidator : AbstractValidator<CreateDependencyRequest>
{
    public CreateDependencyRequestValidator()
    {
        RuleFor(x => x.SourceServiceId)
            .NotEmpty().WithMessage("SourceServiceId is required.");

        RuleFor(x => x.TargetServiceId)
            .NotEmpty().WithMessage("TargetServiceId is required.")
            .NotEqual(x => x.SourceServiceId).WithMessage("Source and Target service cannot be the same (self-dependency is invalid).");

        RuleFor(x => x.CommunicationType)
            .IsInEnum().WithMessage("CommunicationType is invalid.");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status is invalid.");
    }
}
