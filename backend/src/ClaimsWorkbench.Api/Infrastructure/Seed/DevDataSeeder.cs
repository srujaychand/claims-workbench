using ClaimsWorkbench.Api.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaimsWorkbench.Api.Infrastructure.Seed;

/// <summary>
/// Development-only database setup: applies migrations and seeds demo data once (CLAUDE.md §6).
/// Data is deterministic (derived from the row index) but dated relative to "now", so there are always
/// SLA-overdue and due-soon claims. Passwords are dev-only and listed in the README.
/// </summary>
public sealed partial class DevDataSeeder(
    ClaimsDbContext db,
    UserManager<AppUser> users,
    RoleManager<IdentityRole<Guid>> roles,
    MarketCatalog markets,
    ILogger<DevDataSeeder> logger)
{
    public const string DevPassword = "DevOnly-Pass1!";

    private static readonly ClaimStatus[] AllStatuses = Enum.GetValues<ClaimStatus>();
    private static readonly Market[] AllMarkets = Enum.GetValues<Market>();

    private DateTime _now;

    public static async Task RunAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DevDataSeeder>();
        await seeder.MigrateAndSeedAsync();
    }

    public async Task MigrateAndSeedAsync()
    {
        await db.Database.MigrateAsync();
        if (await db.Users.AnyAsync())
        {
            LogAlreadySeeded(logger);
            return;
        }

        _now = DateTime.UtcNow;
        var (supervisors, adjusters) = await SeedUsersAsync();
        var repairers = SeedRepairers();
        var policies = SeedPolicies();
        var claimCount = SeedClaims(policies, supervisors, adjusters, repairers);
        await db.SaveChangesAsync();

        LogSeeded(logger, supervisors.Count + adjusters.Count, repairers.Count, policies.Count, claimCount);
    }

    // ---------------------------------------------------------------- users

    private async Task<(List<AppUser> Supervisors, List<AppUser> Adjusters)> SeedUsersAsync()
    {
        foreach (var role in new[] { Roles.Adjuster, Roles.Supervisor })
            await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });

        var supervisors = new List<AppUser>
        {
            await CreateUserAsync("Sarah Mitchell", Roles.Supervisor, AllMarkets),
            await CreateUserAsync("Rahul Verma", Roles.Supervisor, AllMarkets),
        };
        var adjusters = new List<AppUser>
        {
            await CreateUserAsync("Priya Sharma", Roles.Adjuster, [Market.UK, Market.IE, Market.IN]),
            await CreateUserAsync("Ahmed Al-Mansouri", Roles.Adjuster, [Market.AE, Market.IN]),
            await CreateUserAsync("Wei Ling Tan", Roles.Adjuster, [Market.SG, Market.AU]),
            await CreateUserAsync("Liam Walker", Roles.Adjuster, [Market.AU, Market.UK, Market.IE]),
        };
        return (supervisors, adjusters);
    }

    private async Task<AppUser> CreateUserAsync(string fullName, string role, Market[] userMarkets)
    {
        var email = fullName.ToLowerInvariant().Replace(" ", ".").Replace("-", "") + "@protectyou.example";
        var user = new AppUser
        {
            Id = Guid.CreateVersion7(),
            FullName = fullName,
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            Markets = [.. userMarkets],
        };
        Ensure(await users.CreateAsync(user, DevPassword));
        Ensure(await users.AddToRoleAsync(user, role));
        return user;
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Seeding users failed: " + string.Join("; ", result.Errors.Select(e => e.Code)));
    }

    // ---------------------------------------------------------------- repairers

    private List<Repairer> SeedRepairers()
    {
        (string Name, Market Market, string Phone)[] data =
        [
            ("Northside Auto Body", Market.UK, "+44 20 7946 0101"),
            ("Thames Valley Repairs", Market.UK, "+44 118 496 0202"),
            ("Liffey Motor Works", Market.IE, "+353 1 555 0303"),
            ("Mumbai Precision Garage", Market.IN, "+91 22 5555 0404"),
            ("Gulf Coast Auto Care", Market.AE, "+971 4 555 0505"),
            ("Lion City Panel Beaters", Market.SG, "+65 6555 0606"),
            ("Harbour Smash Repairs", Market.AU, "+61 2 5550 0707"),
            ("Outback Building Restorations", Market.AU, "+61 8 5550 0808"),
        ];
        var repairers = data.Select(d => new Repairer
        {
            Id = Guid.CreateVersion7(),
            Name = d.Name,
            Market = d.Market,
            Phone = d.Phone,
            Email = "claims@" + d.Name.ToLowerInvariant().Replace(" ", "") + ".example",
        }).ToList();
        db.Repairers.AddRange(repairers);
        return repairers;
    }

    // ---------------------------------------------------------------- policies

    private static readonly Dictionary<Market, string[]> HolderNames = new()
    {
        [Market.UK] = ["Daniel Hughes", "Emma Clarke", "Oliver Bennett", "Sophie Turner"],
        [Market.IE] = ["Aoife Murphy", "Ciaran Byrne", "Niamh Kelly"],
        [Market.IN] = ["Arjun Mehta", "Kavya Iyer", "Rohan Gupta"],
        [Market.AE] = ["Fatima Al-Zahra", "Omar Haddad", "Layla Nasser"],
        [Market.SG] = ["Jun Wei Lim", "Mei Ling Goh", "Rajesh Kumar"],
        [Market.AU] = ["Jack Thompson", "Chloe Wilson", "Lachlan Brown"],
    };

    /// <summary>Rough exchange factor from GBP so amounts look plausible in every currency.</summary>
    private static decimal Scale(Market m) => m switch
    {
        Market.IE => 1.15m, Market.IN => 100m, Market.AE => 4.5m, Market.SG => 1.7m, Market.AU => 1.9m, _ => 1m,
    };

    private List<Policy> SeedPolicies()
    {
        var policies = new List<Policy>();
        var today = DateOnly.FromDateTime(_now);
        for (var p = 0; p < 20; p++)
        {
            var market = AllMarkets[p % AllMarkets.Length];
            var lossType = (p / AllMarkets.Length) % 2 == 0 ? LossType.Motor : LossType.Property;
            var names = HolderNames[market];
            // Policies 18 and 19 expired 120 days ago: their claims show the "loss date not covered" warning.
            var inception = p >= 18 ? today.AddDays(-485) : today.AddDays(-30 - (p * 17 % 300));
            var scale = Scale(market);

            policies.Add(new Policy
            {
                Id = Guid.CreateVersion7(),
                PolicyNumber = $"POL-{market}-{(lossType == LossType.Motor ? "M" : "P")}-{100200 + p * 37}",
                HolderName = names[p / AllMarkets.Length % names.Length],
                Product = lossType == LossType.Motor
                    ? (p % 3 == 0 ? "Third Party, Fire & Theft" : "Comprehensive Motor")
                    : (p % 3 == 0 ? "Commercial Property" : "Home Buildings & Contents"),
                Market = market,
                LossType = lossType,
                InceptionDate = inception,
                ExpiryDate = inception.AddYears(1).AddDays(-1),
                Currency = markets[market].Currency,
                ExcessAmount = Math.Round((lossType == LossType.Motor ? 250m : 1000m) * scale, 2),
                CoverageLimitAmount = Math.Round((lossType == LossType.Motor ? 50_000m : 500_000m) * scale, 2),
            });
        }
        db.Policies.AddRange(policies);
        return policies;
    }

    // ---------------------------------------------------------------- claims

    private static readonly string[] ThirdPartyNames =
        ["Marcus Reid", "Anita Desai", "Tom Gallagher", "Hana Yusuf", "Kenji Sato", "Grace O'Neill", "Ben Carter"];

    private static readonly Dictionary<Market, string> Places = new()
    {
        [Market.UK] = "M25 J10, Surrey", [Market.IE] = "N7, Clondalkin, Dublin", [Market.IN] = "Western Express Hwy, Mumbai",
        [Market.AE] = "Sheikh Zayed Rd, Dubai", [Market.SG] = "PIE near Toa Payoh, Singapore", [Market.AU] = "Pacific Hwy, Sydney",
    };

    private static readonly Dictionary<Market, string> Addresses = new()
    {
        [Market.UK] = "14 Elm Grove, Guildford GU1 4AB", [Market.IE] = "22 Seafield Rd, Clontarf, Dublin 3",
        [Market.IN] = "Flat 802, Sea Breeze Apts, Bandra West, Mumbai 400050", [Market.AE] = "Villa 7, Al Barsha 2, Dubai",
        [Market.SG] = "#12-34, 88 Toa Payoh Lorong 1, Singapore 310088", [Market.AU] = "5 Banksia St, Chatswood NSW 2067",
    };

    private int SeedClaims(List<Policy> policies, List<AppUser> supervisors, List<AppUser> adjusters, List<Repairer> repairers)
    {
        const int count = 40;
        for (var i = 0; i < count; i++)
        {
            var market = AllMarkets[i % AllMarkets.Length];
            var lossType = (i / AllMarkets.Length) % 2 == 0 ? LossType.Motor : LossType.Property;
            var candidates = policies.Where(p => p.Market == market && p.LossType == lossType).ToList();
            var policy = candidates[i % candidates.Count];
            var status = AllStatuses[i % AllStatuses.Length];
            var settings = markets[market];
            var scale = Scale(market);

            // Spread report dates 1–38 days back; with 21–45 day SLAs some open claims are overdue or due soon.
            var reportedAt = _now.AddDays(-(1 + i * 11 % 38)).AddHours(-(i % 9));
            var lossDate = policy.ExpiryDate < DateOnly.FromDateTime(reportedAt)
                ? policy.ExpiryDate.AddDays(10 + i % 20)                      // after expiry → not covered
                : DateOnly.FromDateTime(reportedAt).AddDays(-(1 + i % 5));
            var thirdParty = i % 4 == 3;
            var estimated = Math.Round((lossType == LossType.Motor ? 500m + i * 337 % 14_000 : 2_000m + i * 2_731 % 78_000) * scale, 2);

            var adjuster = status == ClaimStatus.New
                ? null
                : adjusters.Where(a => a.Markets.Contains(market)).ElementAt(i / AllMarkets.Length % adjusters.Count(a => a.Markets.Contains(market)));   // rotate per market, so each adjuster gets a mix of statuses

            var claim = new Claim
            {
                Id = Guid.CreateVersion7(reportedAt),
                ClaimNumber = $"CLM-{market}-2026-{317 + i:D6}",
                PolicyId = policy.Id,
                Market = market,
                LossType = lossType,
                Status = status,
                Priority = (Priority)(i * 7 % 4),
                AssignedAdjusterId = adjuster?.Id,
                ClaimantName = thirdParty ? ThirdPartyNames[i % ThirdPartyNames.Length] : policy.HolderName,
                ClaimantType = thirdParty ? ClaimantType.ThirdParty : ClaimantType.Policyholder,
                ClaimantEmail = i % 5 == 4 ? null : $"claimant{i + 1}@example.com",
                ClaimantPhone = i % 6 == 5 ? null : $"+00 5550 {1000 + i}",
                LossDate = lossDate,
                LossLocation = lossType == LossType.Motor ? Places[market] : Addresses[market],
                LossDescription = lossType == LossType.Motor
                    ? (i % 2 == 0 ? "Rear-end collision in slow traffic; rear bumper and boot lid damaged." : "Side-swiped while parked; nearside doors and mirror damaged.")
                    : (i % 2 == 0 ? "Burst pipe in upstairs bathroom; water damage to ceiling and flooring below." : "Storm damage: roof tiles dislodged and water ingress to loft."),
                VehicleRegistration = lossType == LossType.Motor ? $"{market}{i:D2} {(char)('A' + i % 26)}{(char)('K' + i % 10)}{100 + i}" : null,
                PropertyAddress = lossType == LossType.Property ? Addresses[market] : null,
                Currency = settings.Currency,
                EstimatedAmount = estimated,
                ReportedAt = reportedAt,
                SlaDueDate = markets.SlaDueDate(market, reportedAt),
            };
            db.Claims.Add(claim);

            var supervisor = supervisors[i % supervisors.Count];
            AddHistory(claim, i, supervisor, adjuster, policy, repairers.Where(r => r.Market == market).ToList());
        }
        return count;
    }

    /// <summary>Writes a timeline consistent with the claim's current status, plus notes and repairer messages.</summary>
    private void AddHistory(Claim claim, int i, AppUser supervisor, AppUser? adjuster, Policy policy, List<Repairer> repairers)
    {
        var path = StatusPath(claim.Status, i);
        var end = claim.Status == ClaimStatus.Closed ? claim.ReportedAt + (_now - claim.ReportedAt) * 0.8 : _now.AddHours(-1);
        var steps = path.Count + 3;
        DateTime At(int step) => claim.ReportedAt + (end - claim.ReportedAt) * step / steps;

        db.ClaimActivities.Add(ActivityFactory.Created(claim.Id, claim.ReportedAt));
        if (adjuster is null) return;   // New: not yet assigned

        db.ClaimActivities.Add(ActivityFactory.Assigned(claim.Id, supervisor.Id, At(1), null, UserRef.From(adjuster)));

        var from = ClaimStatus.Assigned;
        var step = 2;
        foreach (var to in path)
        {
            string? reason = to switch
            {
                ClaimStatus.AwaitingInfo => "Waiting for repair estimate and photos from claimant.",
                ClaimStatus.Declined => "Loss falls under a policy exclusion (wear and tear).",
                _ => null,
            };
            MoneyData? approved = null;
            if (to == ClaimStatus.Approved)
            {
                claim.ApprovedAmount = Math.Min(Math.Round(claim.EstimatedAmount * 0.9m, 2), policy.CoverageLimitAmount);
                approved = new MoneyData(claim.ApprovedAmount.Value, claim.Currency);
            }
            db.ClaimActivities.Add(ActivityFactory.StatusChanged(claim.Id, adjuster.Id, At(step++), from, to, reason, approved));
            from = to;
        }
        if (claim.Status == ClaimStatus.Closed) claim.ClosedAt = At(step - 1);

        if (claim.Status is ClaimStatus.UnderReview or ClaimStatus.AwaitingInfo)
            db.ClaimActivities.Add(ActivityFactory.NoteAdded(claim.Id, adjuster.Id, At(step),
                "Called claimant to confirm loss details; photos to follow by Friday."));

        // Repairer conversation on claims that have reached review.
        if (path.Count == 0 || repairers.Count == 0) return;
        var repairer = repairers[i % repairers.Count];
        // The conversation sits between timeline steps 2 and 3, so it never passes `end` (≤ seed time).
        // Fixed hour offsets used to put replies in the future on recently reported claims.
        var gap = At(3) - At(2);
        var sentAt = At(2) + gap * 0.2;
        var outbound = new RepairerMessage
        {
            Id = Guid.CreateVersion7(sentAt),
            ClaimId = claim.Id,
            RepairerId = repairer.Id,
            Direction = MessageDirection.Outbound,
            Body = claim.LossType == LossType.Motor
                ? "Please send an itemised repair quote and photos of the damage."
                : "Please arrange an inspection and send a quote for remedial works.",
            SentById = adjuster.Id,
            SentAt = sentAt,
            Status = MessageStatus.Sent,
        };
        db.RepairerMessages.Add(outbound);
        db.ClaimActivities.Add(ActivityFactory.MessageSent(claim.Id, adjuster.Id, sentAt, outbound.Id, RepairerRef.From(repairer)));

        if (i % 3 == 0) return;   // no reply yet
        var replyAt = At(2) + gap * 0.6;
        var inbound = new RepairerMessage
        {
            Id = Guid.CreateVersion7(replyAt),
            ClaimId = claim.Id,
            RepairerId = repairer.Id,
            Direction = MessageDirection.Inbound,
            Body = $"Quote attached: {claim.Currency} {claim.EstimatedAmount:N2} including tax. We can start within 3 working days.",
            SentAt = replyAt,
            Status = MessageStatus.Sent,
            // Unread on roughly half of the open claims, so the caseload shows unread counts.
            ReadAt = claim.Status != ClaimStatus.Closed && i % 2 == 0 ? null : At(2) + gap * 0.8,
        };
        db.RepairerMessages.Add(inbound);
        db.ClaimActivities.Add(ActivityFactory.MessageReceived(claim.Id, replyAt, inbound.Id, RepairerRef.From(repairer)));
    }

    /// <summary>Statuses after Assigned, in order, that lead to the target status.</summary>
    private static List<ClaimStatus> StatusPath(ClaimStatus target, int i) => target switch
    {
        ClaimStatus.New or ClaimStatus.Assigned => [],
        ClaimStatus.UnderReview => [ClaimStatus.UnderReview],
        ClaimStatus.AwaitingInfo => [ClaimStatus.UnderReview, ClaimStatus.AwaitingInfo],
        ClaimStatus.Approved => [ClaimStatus.UnderReview, ClaimStatus.Approved],
        ClaimStatus.Declined => [ClaimStatus.UnderReview, ClaimStatus.Declined],
        ClaimStatus.Settled => [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled],
        ClaimStatus.Closed => i / AllStatuses.Length % 2 == 0   // alternate settled vs declined closures
            ? [ClaimStatus.UnderReview, ClaimStatus.Approved, ClaimStatus.Settled, ClaimStatus.Closed]
            : [ClaimStatus.UnderReview, ClaimStatus.Declined, ClaimStatus.Closed],
        _ => [],
    };

    [LoggerMessage(Level = LogLevel.Information, Message = "Seed data already present; skipping")]
    private static partial void LogAlreadySeeded(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {UserCount} users, {RepairerCount} repairers, {PolicyCount} policies, {ClaimCount} claims")]
    private static partial void LogSeeded(ILogger logger, int userCount, int repairerCount, int policyCount, int claimCount);
}
