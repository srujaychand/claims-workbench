using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace ClaimsWorkbench.Api.Domain;

public sealed record UserRef(Guid Id, string Name)
{
    public static UserRef From(AppUser user) => new(user.Id, user.FullName);
}

public sealed record RepairerRef(Guid Id, string Name)
{
    public static RepairerRef From(Repairer repairer) => new(repairer.Id, repairer.Name);
}

public sealed record MoneyData(decimal Amount, string Currency);

/// <summary>
/// Builds <see cref="ClaimActivity"/> rows with the summary text and the type-specific <c>data</c> payload
/// defined in docs/api-contract.md §5.3. The single place that knows those shapes; used by the seeder
/// and by the claim services.
/// </summary>
public static partial class ActivityFactory
{
    // Nulls are written (e.g. "fromAdjuster": null); only fields the contract marks optional are left out.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static ClaimActivity Created(Guid claimId, DateTimeOffset at) =>
        New(claimId, ActivityType.Created, null, at, "Claim created", new { });

    public static ClaimActivity Assigned(Guid claimId, Guid byId, DateTimeOffset at, UserRef? fromAdjuster, UserRef toAdjuster) =>
        New(claimId, ActivityType.Assigned, byId, at,
            fromAdjuster is null ? $"Assigned to {toAdjuster.Name}" : $"Reassigned from {fromAdjuster.Name} to {toAdjuster.Name}",
            new { fromAdjuster, toAdjuster });

    public static ClaimActivity StatusChanged(Guid claimId, Guid byId, DateTimeOffset at, ClaimStatus from, ClaimStatus to,
        string? reason = null, MoneyData? approvedAmount = null)
    {
        // reason? and approvedAmount? are optional keys in the contract: include them only when present.
        var data = new Dictionary<string, object> { ["from"] = from, ["to"] = to };
        if (reason is not null) data["reason"] = reason;
        if (approvedAmount is not null) data["approvedAmount"] = approvedAmount;
        return New(claimId, ActivityType.StatusChanged, byId, at, $"Status changed from {Display(from)} to {Display(to)}", data);
    }

    public static ClaimActivity ClaimUpdated(Guid claimId, Guid byId, DateTimeOffset at, IReadOnlyList<string> changedFields) =>
        New(claimId, ActivityType.ClaimUpdated, byId, at, $"Claim details updated ({string.Join(", ", changedFields)})", new { changedFields });

    public static ClaimActivity NoteAdded(Guid claimId, Guid byId, DateTimeOffset at, string text) =>
        New(claimId, ActivityType.NoteAdded, byId, at, "Note added", new { text });

    public static ClaimActivity DocumentUploaded(Guid claimId, Guid byId, DateTimeOffset at, ClaimDocument document) =>
        New(claimId, ActivityType.DocumentUploaded, byId, at, $"Document uploaded: {document.FileName}",
            new { documentId = document.Id, fileName = document.FileName, category = document.Category });

    public static ClaimActivity MessageSent(Guid claimId, Guid byId, DateTimeOffset at, Guid messageId, RepairerRef repairer) =>
        New(claimId, ActivityType.MessageSent, byId, at, $"Message sent to {repairer.Name}", new { messageId, repairer });

    public static ClaimActivity MessageReceived(Guid claimId, DateTimeOffset at, Guid messageId, RepairerRef repairer) =>
        New(claimId, ActivityType.MessageReceived, null, at, $"Message received from {repairer.Name}", new { messageId, repairer });

    /// <summary>"UnderReview" → "Under Review".</summary>
    public static string Display(ClaimStatus status) => PascalWords().Replace(status.ToString(), " $1");

    private static ClaimActivity New(Guid claimId, ActivityType type, Guid? byId, DateTimeOffset at, string summary, object data) => new()
    {
        Id = Guid.CreateVersion7(at),
        ClaimId = claimId,
        Type = type,
        CreatedById = byId,
        CreatedAt = at,
        Summary = summary,
        DataJson = JsonSerializer.Serialize(data, Json),
    };

    [GeneratedRegex("(?<!^)([A-Z])")]
    private static partial Regex PascalWords();
}
