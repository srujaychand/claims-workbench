using Microsoft.AspNetCore.Identity;

namespace ClaimsWorkbench.Api.Domain;

/// <summary>An adjuster or supervisor. Role membership uses Identity roles (<see cref="Roles"/>).</summary>
public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";

    /// <summary>Markets this user covers. An adjuster can only be assigned claims in these markets.</summary>
    public List<Market> Markets { get; set; } = [];
}
