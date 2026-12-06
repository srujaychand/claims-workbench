namespace ClaimsWorkbench.Api.Domain;

// All enums are stored and serialised as strings (CLAUDE.md §6). Values match docs/api-contract.md §3.

public enum ClaimStatus { New, Assigned, UnderReview, AwaitingInfo, Approved, Declined, Settled, Closed }

public enum LossType { Motor, Property }

public enum ClaimantType { Policyholder, ThirdParty }

/// <summary>Declared in severity order so numeric comparison sorts by severity.</summary>
public enum Priority { Low, Medium, High, Urgent }

public enum Market { UK, IE, IN, AE, SG, AU }

public enum DocumentCategory { Photo, Estimate, Invoice, PoliceReport, Correspondence, Other }

public enum MessageDirection { Outbound, Inbound }

/// <summary>Only <c>Sent</c> today: delivery is synchronous. Pending/Failed arrive with async delivery (docs/FUTURE.md §3).</summary>
public enum MessageStatus { Sent }

public enum ActivityType
{
    Created, Assigned, StatusChanged, ClaimUpdated, NoteAdded, DocumentUploaded, MessageSent, MessageReceived
}

public static class Roles
{
    public const string Adjuster = "Adjuster";
    public const string Supervisor = "Supervisor";
}
