using System.ComponentModel.DataAnnotations;

namespace Gareth.Services;

public sealed record ApiOptions
{
    public const string Section = "Api";

    [Required(ErrorMessage = "Set Api:BaseUrl to the API's address, such as http://localhost:8900/.")]
    [Url(ErrorMessage = "Set Api:BaseUrl to the API's http or https address, such as http://localhost:8900/.")]
    public string BaseUrl { get; init; } = string.Empty;

    public string AdminKey { get; init; } = string.Empty;
}
