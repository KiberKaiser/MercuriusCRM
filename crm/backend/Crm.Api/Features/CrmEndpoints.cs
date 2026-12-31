using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Crm.Api.Common;
using Crm.Api.Data;
using Crm.Api.Domain.Entities;
using Crm.Api.Features.Chats;
using Crm.Api.Features.Expenses;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Crm.Api.Features;

public static class CrmEndpoints
{
    public static void MapCrmEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapPost("/register", RegisterAsync);
        auth.MapPost("/login", LoginAsync);
        auth.MapPost("/accept-invitation", AcceptInvitationAsync);
        auth.MapGet("/me", (ClaimsPrincipal user) => Results.Ok(new
        {
            id = user.FindFirstValue(ClaimTypes.NameIdentifier),
            login = user.FindFirstValue("login"),
            firstName = user.FindFirstValue("first_name"),
            lastName = user.FindFirstValue("last_name"),
            email = user.FindFirstValue(ClaimTypes.Email),
            role = user.FindFirstValue(ClaimTypes.Role),
        })).RequireAuthorization();
        app.MapGet("/api/public/invoices/{token}", PublicInvoiceAsync);

        var api = app.MapGroup("/api").RequireAuthorization();
        api.MapGet("/clients", ListClientsAsync);
        api.MapPost("/clients", CreateClientAsync);
        api.MapGet("/clients/{id}", GetClientAsync);
        api.MapPatch("/clients/{id}", UpdateClientAsync);
        api.MapDelete("/clients/{id}", DeleteClientAsync);
        api.MapGet("/proposals", ListProposalsAsync);
        api.MapPost("/proposals", CreateProposalAsync);
        api.MapPatch("/proposals/{id}/status", UpdateProposalStatusAsync);
        api.MapPost("/proposals/{id}/convert", ConvertProposalAsync);
        api.MapGet("/projects", ListProjectsAsync);
        api.MapPost("/projects", CreateProjectAsync);
        api.MapGet("/expenses", ListExpensesAsync)
            .WithName("ListExpenses")
            .WithSummary("List workspace expenses")
            .WithDescription("Returns expenses scoped to the authenticated workspace, optionally filtered by date range and category.")
            .Produces<IReadOnlyList<ExpenseResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden);
        api.MapPost("/expenses", CreateExpenseAsync)
            .WithName("CreateExpense")
            .WithSummary("Record a workspace expense")
            .WithDescription("Creates an expense in the authenticated workspace and associates it with a project when supplied.")
            .Produces<ExpenseResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden);
        api.MapDelete("/expenses/{id}", DeleteExpenseAsync)
            .WithName("DeleteExpense")
            .WithSummary("Delete a workspace expense")
            .WithDescription("Deletes an expense belonging to the authenticated workspace.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status403Forbidden);
        api.MapGet("/projects/{id}", GetProjectAsync);
        api.MapPatch("/projects/{id}/status", UpdateProjectStatusAsync);
        api.MapGet("/projects/{id}/members", ListProjectMembersAsync);
        api.MapPost("/projects/{id}/members", AssignProjectMemberAsync);
        api.MapGet("/projects/{id}/milestones", ListProjectMilestonesAsync);
        api.MapPost("/projects/{id}/milestones", CreateProjectMilestoneAsync);
        api.MapPatch("/projects/{id}/milestones/{milestoneId}/complete", CompleteProjectMilestoneAsync);
        api.MapPost("/projects/{id}/milestones/{milestoneId}/invoice", CreateMilestoneInvoiceAsync);
        api.MapGet("/projects/{id}/retainer-periods", ListRetainerPeriodsAsync);
        api.MapPost("/projects/{id}/retainer-periods/ensure-current", EnsureCurrentRetainerPeriodAsync);
        api.MapGet("/time", ListTimeEntriesAsync);
        api.MapPost("/time", CreateTimeEntryAsync);
        api.MapPost("/time/start", StartTimerAsync);
        api.MapPost("/time/{id}/stop", StopTimerAsync);
        api.MapGet("/invoices", ListInvoicesAsync);
        api.MapPost("/invoices", CreateInvoiceAsync);
        api.MapPatch("/invoices/{id}/send", SendInvoiceAsync);
        api.MapPost("/invoices/{id}/payments", AddPaymentAsync);
        api.MapGet("/payments", ListPaymentsAsync);
        api.MapGet("/dashboard", DashboardAsync);
        api.MapGet("/team", ListTeamAsync);
        api.MapPost("/team/invitations", InviteAsync);
        api.MapPatch("/team/{id}", UpdateTeamMemberAsync)
            .WithName("UpdateTeamMember")
            .WithSummary("Update a team member's login and password")
            .WithDescription("Allows a workspace owner to change a non-owner member's login and optionally set a new password.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
        api.MapDelete("/team/{id}", RemoveTeamMemberAsync)
            .WithName("RemoveTeamMember")
            .WithSummary("Remove a member from the workspace")
            .WithDescription("Revokes a non-owner member's access and removes project assignments while retaining historical time entries. Returns success if the member is already absent.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);
        api.MapGet("/projects/{id}/messages", ListMessagesAsync);
        api.MapPost("/projects/{id}/messages", CreateMessageAsync);
        api.MapGet("/telegram/conversations", ListTelegramConversationsAsync)
            .WithName("ListTelegramConversations")
            .WithSummary("List registered Telegram customers with an active CRM conversation")
            .Produces<IReadOnlyList<TelegramConversationResponse>>(StatusCodes.Status200OK);
        api.MapGet("/telegram/conversations/{id}/messages", ListTelegramConversationMessagesAsync)
            .WithName("ListTelegramConversationMessages")
            .WithSummary("List messages in a Telegram customer conversation")
            .Produces<IReadOnlyList<TelegramConversationMessageResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
        api.MapPost("/telegram/conversations/{id}/messages", CreateTelegramConversationMessageAsync)
            .WithName("CreateTelegramConversationMessage")
            .WithSummary("Send a message to a Telegram customer")
            .Produces<TelegramConversationMessageResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        api.MapPost("/telegram/conversations/{id}/media", CreateTelegramConversationMediaAsync)
            .WithName("CreateTelegramConversationMedia")
            .WithSummary("Send an image, file, or voice message to a Telegram customer")
            .DisableAntiforgery()
            .Produces<TelegramConversationMessageResponse>(StatusCodes.Status201Created);
        api.MapGet("/telegram/conversations/{id}/messages/{messageId}/media", DownloadTelegramConversationMediaAsync)
            .WithName("DownloadTelegramConversationMedia")
            .WithSummary("Download media attached to a Telegram conversation message")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
        api.MapPatch("/telegram/conversations/{id}/label", UpdateTelegramConversationLabelAsync)
            .WithName("UpdateTelegramConversationLabel")
            .WithSummary("Set an optional display label for a Telegram customer conversation")
            .Produces<TelegramConversationResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);
        api.MapDelete("/telegram/conversations/{id}", DeleteTelegramConversationAsync)
            .WithName("DeleteTelegramConversation")
            .WithSummary("Delete a Telegram customer conversation and all its messages")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
        api.MapDelete("/telegram/conversations/{id}/messages", ClearTelegramConversationHistoryAsync)
            .WithName("ClearTelegramConversationHistory")
            .WithSummary("Clear all messages in a Telegram customer conversation")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
        api.MapGet("/telegram/bot", GetTelegramBotStatusAsync)
            .WithName("GetTelegramBotStatus")
            .WithSummary("Get workspace Telegram bot status")
            .Produces<TelegramBotStatusResponse>(StatusCodes.Status200OK);
        api.MapPut("/telegram/bot", ConfigureTelegramBotAsync)
            .WithName("ConfigureTelegramBot")
            .WithSummary("Configure the workspace Telegram bot")
            .Produces<TelegramBotStatusResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        api.MapDelete("/telegram/bot", RemoveTelegramBotAsync)
            .WithName("RemoveTelegramBot")
            .WithSummary("Remove the workspace Telegram bot configuration")
            .Produces(StatusCodes.Status204NoContent);
        api.MapGet("/projects/{id}/telegram", GetProjectTelegramStatusAsync)
            .WithName("GetProjectTelegramStatus")
            .WithSummary("Get Telegram connection status for a project")
            .Produces<ProjectTelegramStatusResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
        api.MapPost("/projects/{id}/telegram/connect", CreateProjectTelegramLinkAsync)
            .WithName("CreateProjectTelegramLink")
            .WithSummary("Create a one-time Telegram connection link for a project")
            .Produces<TelegramConnectLinkResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        api.MapDelete("/projects/{id}/telegram", RemoveProjectTelegramLinkAsync)
            .WithName("RemoveProjectTelegramLink")
            .WithSummary("Disconnect Telegram from a project")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> RegisterAsync(RegisterRequest request, UserManager<AppUser> users, AppDbContext db, IConfiguration config, IWebHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(request.Login) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.WorkspaceName))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["registration"] = ["Login, first name, last name, password and workspace name are required."] });
        if (request.FirstName.Trim().Length > 100 || request.LastName.Trim().Length > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["First and last names cannot exceed 100 characters."] });

        var workspace = new Workspace { Name = request.WorkspaceName.Trim() };
        db.Workspaces.Add(workspace);
        var user = new AppUser
        {
            UserName = request.Login.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Role = "Owner",
            WorkspaceId = workspace.Id,
        };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Results.ValidationProblem(result.Errors.ToDictionary(error => error.Code, error => new[] { error.Description }));
        return Results.Ok(CreateAuthResponse(user, config, environment));
    }

    private static async Task<IResult> LoginAsync(LoginRequest request, UserManager<AppUser> users, SignInManager<AppUser> signInManager, IConfiguration config, IWebHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
            return Results.Unauthorized();
        var user = await users.FindByNameAsync(request.Login.Trim());
        if (user is null || string.IsNullOrWhiteSpace(user.WorkspaceId))
            return Results.Unauthorized();
        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return Results.Unauthorized();
        return Results.Ok(CreateAuthResponse(user, config, environment));
    }

    private static async Task<IResult> AcceptInvitationAsync(AcceptInvitationRequest request, UserManager<AppUser> users, AppDbContext db, IConfiguration config, IWebHostEnvironment environment)
    {
        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Login) ||
            string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.LastName) ||
            string.IsNullOrWhiteSpace(request.Password) ||
            string.IsNullOrWhiteSpace(request.Token))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["invitation"] = ["Email, login, first name, last name, password and invitation token are required."] });
        if (request.FirstName.Trim().Length > 100 || request.LastName.Trim().Length > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["First and last names cannot exceed 100 characters."] });
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(request.Token))).ToLowerInvariant();
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        var invitation = await db.Invitations.FirstOrDefaultAsync(item =>
            item.Email == normalizedEmail &&
            item.TokenHash == tokenHash &&
            item.AcceptedAt == null &&
            item.ExpiresAt > DateTime.UtcNow);
        if (invitation is null) return Results.NotFound();
        if (await users.FindByEmailAsync(request.Email.Trim()) is not null)
            return Results.Conflict(new { error = "An account with this email already exists." });

        var user = new AppUser
        {
            UserName = request.Login.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim(),
            Role = invitation.Role,
            WorkspaceId = invitation.WorkspaceId,
        };
        var createResult = await users.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return Results.ValidationProblem(createResult.Errors.ToDictionary(error => error.Code, error => new[] { error.Description }));
        invitation.AcceptedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return Results.Ok(CreateAuthResponse(user, config, environment));
    }

    private static AuthResponse CreateAuthResponse(AppUser user, IConfiguration config, IWebHostEnvironment environment) =>
        new(CreateToken(user, config, environment), user.Id, user.UserName!, user.FirstName, user.LastName, user.Email, user.Role);

    private static string CreateToken(AppUser user, IConfiguration config, IWebHostEnvironment environment)
    {
        var rawKey = config["Jwt:SigningKey"];
        if (string.IsNullOrWhiteSpace(rawKey) && environment.IsDevelopment())
            rawKey = Environment.GetEnvironmentVariable("CRM_DEV_JWT_KEY");
        if (string.IsNullOrWhiteSpace(rawKey))
            throw new InvalidOperationException("JWT signing key is not configured.");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(rawKey));
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, DisplayName(user)),
            new Claim("login", user.UserName ?? string.Empty),
            new Claim("first_name", user.FirstName),
            new Claim("last_name", user.LastName),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("workspace_id", user.WorkspaceId ?? string.Empty),
        };
        if (!string.IsNullOrWhiteSpace(user.SecurityStamp))
            claims.Add(new Claim("security_stamp", user.SecurityStamp));
        if (!string.IsNullOrWhiteSpace(user.Email))
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        var token = new JwtSecurityToken("MercuriusCRM", "MercuriusCRM", claims, expires: DateTime.UtcNow.AddHours(16), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string DisplayName(AppUser user)
    {
        var fullName = string.Join(" ", new[] { user.FirstName, user.LastName }.Where(name => !string.IsNullOrWhiteSpace(name)));
        return fullName.Length > 0 ? fullName : user.UserName ?? string.Empty;
    }

    private static string? WorkspaceId(ClaimsPrincipal user) => user.FindFirstValue("workspace_id");
    private static string UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    private static bool IsExecutor(ClaimsPrincipal user) => user.IsInRole("Executor");
    private static bool CanManage(ClaimsPrincipal user) => user.IsInRole("Owner") || user.IsInRole("Manager");

    private static IQueryable<Project> VisibleProjects(AppDbContext db, ClaimsPrincipal user, string workspaceId)
    {
        var projects = db.Projects.Where(project => project.WorkspaceId == workspaceId);
        return IsExecutor(user)
            ? projects.Where(project => db.ProjectMembers.Any(member => member.ProjectId == project.Id && member.UserId == UserId(user)))
            : projects;
    }

    private static async Task<IResult> ListClientsAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (IsExecutor(user)) return Results.Forbid();
        var clients = await db.Clients.AsNoTracking().Where(client => client.WorkspaceId == workspaceId).OrderBy(client => client.Name).ToListAsync();
        return Results.Ok(clients);
    }

    private static async Task<IResult> CreateClientAsync(
        ClientRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Currency.Length != 3)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["A client name and three-letter currency are required."] });
        string? normalizedPhone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            if (!PhoneNumber.TryNormalize(request.Phone, out var validPhone))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["phone"] = ["Enter a valid phone number with country code."] });
            normalizedPhone = validPhone;
        }
        if (normalizedPhone is not null && await db.Clients.AnyAsync(
            item => item.WorkspaceId == workspaceId && item.Phone == normalizedPhone,
            cancellationToken))
            return Results.Conflict(new { error = "A client with this phone number already exists in this workspace." });

        var client = new Client
        {
            WorkspaceId = workspaceId,
            Name = request.Name.Trim(),
            Company = string.IsNullOrWhiteSpace(request.Company) ? null : request.Company.Trim(),
            Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim(),
            Phone = normalizedPhone,
            Currency = request.Currency.ToUpperInvariant(),
        };
        db.Clients.Add(client);
        await db.SaveChangesAsync(cancellationToken);
        await LogAsync(db, workspaceId, null, "client.created", $"Client {client.Name} created", cancellationToken);
        return Results.Created($"/api/clients/{client.Id}", client);
    }

    private static async Task<IResult> GetClientAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();

        var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        return client is null ? Results.NotFound() : Results.Ok(client);
    }

    private static async Task<IResult> UpdateClientAsync(
        string id,
        ClientRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.Name) || request.Currency.Length != 3)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = ["A client name and three-letter currency are required."] });

        var client = await db.Clients.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (client is null) return Results.NotFound();

        string? normalizedPhone = null;
        if (!string.IsNullOrWhiteSpace(request.Phone))
        {
            if (!PhoneNumber.TryNormalize(request.Phone, out var validPhone))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["phone"] = ["Enter a valid phone number with country code."] });
            normalizedPhone = validPhone;
        }
        if (normalizedPhone is not null && await db.Clients.AnyAsync(
            item => item.WorkspaceId == workspaceId && item.Id != id && item.Phone == normalizedPhone,
            cancellationToken))
            return Results.Conflict(new { error = "A client with this phone number already exists in this workspace." });

        client.Name = request.Name.Trim();
        client.Company = string.IsNullOrWhiteSpace(request.Company) ? null : request.Company.Trim();
        client.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        client.Phone = normalizedPhone;
        client.Currency = request.Currency.ToUpperInvariant();
        await db.SaveChangesAsync(cancellationToken);
        await LogAsync(db, workspaceId, null, "client.updated", $"Client {client.Name} updated", cancellationToken);
        return Results.Ok(client);
    }

    private static async Task<IResult> DeleteClientAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();

        var client = await db.Clients.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (client is null) return Results.NotFound();

        if (await db.Projects.AnyAsync(item => item.WorkspaceId == workspaceId && item.ClientId == id, cancellationToken))
            return Results.Conflict(new { error = "Cannot delete a client with linked projects." });
        if (await db.Proposals.AnyAsync(item => item.WorkspaceId == workspaceId && item.ClientId == id, cancellationToken))
            return Results.Conflict(new { error = "Cannot delete a client with linked proposals." });

        db.Clients.Remove(client);
        await db.SaveChangesAsync(cancellationToken);
        await LogAsync(db, workspaceId, null, "client.deleted", $"Client {client.Name} deleted", cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ListProposalsAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var proposals = await db.Proposals.AsNoTracking()
            .Where(proposal => proposal.WorkspaceId == workspaceId)
            .OrderByDescending(proposal => proposal.CreatedAt)
            .Select(proposal => new ProposalView(
                proposal.Id,
                proposal.ClientId,
                db.Clients.Where(client => client.Id == proposal.ClientId).Select(client => client.Name).FirstOrDefault() ?? string.Empty,
                proposal.ProjectId,
                proposal.Name,
                proposal.Status,
                proposal.Currency,
                proposal.TotalCents,
                proposal.Deadline,
                proposal.CreatedAt,
                db.ProposalItems.Where(item => item.ProposalId == proposal.Id)
                    .OrderBy(item => item.SortOrder)
                    .Select(item => new ProposalItemView(item.Id, item.Name, item.SortOrder, item.Quantity, item.UnitPriceCents, item.AmountCents))
                    .ToList()))
            .ToListAsync();
        return Results.Ok(proposals);
    }

    private static async Task<IResult> CreateProposalAsync(ProposalRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 160 || string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length != 3 ||
            request.Items is null || request.Items.Count is < 1 or > 100)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["proposal"] = ["A name, three-letter currency and between 1 and 100 items are required."] });
        var client = await db.Clients.FirstOrDefaultAsync(item => item.Id == request.ClientId && item.WorkspaceId == workspaceId);
        if (client is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["clientId"] = ["Client was not found in this workspace."] });
        if (request.Items.Any(item => string.IsNullOrWhiteSpace(item.Name) || item.Name.Trim().Length > 160 ||
                                      item.Quantity <= 0 || item.Quantity > 10000 || item.UnitPriceCents <= 0))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["Each item needs a name, positive quantity and positive unit price."] });
        long[] itemAmounts;
        long totalCents;
        try
        {
            itemAmounts = request.Items.Select(item => FinancialMath.CalculateInvoiceCents([(item.Quantity, item.UnitPriceCents)])).ToArray();
            if (itemAmounts.Any(amount => amount <= 0))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["Each item must have a positive amount after rounding to cents."] });
            totalCents = itemAmounts.Aggregate(0L, (sum, amount) => checked(sum + amount));
        }
        catch (OverflowException)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["The proposal total is too large."] });
        }
        if (totalCents <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["items"] = ["The proposal total must be positive."] });

        var proposal = new Proposal
        {
            WorkspaceId = workspaceId,
            ClientId = client.Id,
            Name = name,
            Currency = request.Currency.ToUpperInvariant(),
            TotalCents = totalCents,
            Deadline = request.Deadline,
        };
        db.Proposals.Add(proposal);
        db.ProposalItems.AddRange(request.Items.Select((item, index) => new ProposalItem
        {
            WorkspaceId = workspaceId,
            ProposalId = proposal.Id,
            Name = item.Name.Trim(),
            SortOrder = index,
            Quantity = item.Quantity,
            UnitPriceCents = item.UnitPriceCents,
            AmountCents = itemAmounts[index],
        }));
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, null, "proposal.created", $"Proposal {proposal.Name} created");
        return Results.Created($"/api/proposals/{proposal.Id}", new { proposal.Id, proposal.TotalCents, proposal.Status });
    }

    private static async Task<IResult> UpdateProposalStatusAsync(string id, ProposalStatusRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var proposal = await db.Proposals.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (proposal is null) return Results.NotFound();
        var validTransition = (proposal.Status, request.Status) switch
        {
            ("Draft", "Sent") => true,
            ("Draft", "Accepted") => true,
            ("Sent", "Accepted") => true,
            ("Sent", "Declined") => true,
            _ => false,
        };
        if (!validTransition)
            return Results.Conflict(new { error = "This proposal status transition is not allowed." });
        proposal.Status = request.Status;
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, null, "proposal.status_changed", $"Proposal {proposal.Name} marked {proposal.Status}");
        return Results.Ok(new { proposal.Id, proposal.Status });
    }

    private static async Task<IResult> ConvertProposalAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var proposal = await db.Proposals.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (proposal is null) return Results.NotFound();
        if (proposal.ProjectId is not null)
        {
            var existingProject = await db.Projects.AsNoTracking()
                .FirstOrDefaultAsync(project => project.Id == proposal.ProjectId && project.WorkspaceId == workspaceId);
            return existingProject is null ? Results.Conflict(new { error = "The converted project is no longer available." }) : Results.Ok(existingProject);
        }
        if (proposal.Status != "Accepted")
            return Results.Conflict(new { error = "Only accepted proposals can be converted into projects." });
        var client = await db.Clients.FirstOrDefaultAsync(item => item.Id == proposal.ClientId && item.WorkspaceId == workspaceId);
        if (client is null) return Results.Conflict(new { error = "The proposal client is no longer available." });
        var items = await db.ProposalItems.AsNoTracking()
            .Where(item => item.ProposalId == proposal.Id && item.WorkspaceId == workspaceId)
            .OrderBy(item => item.SortOrder)
            .ToListAsync();
        if (items.Count == 0 || items.Sum(item => item.AmountCents) != proposal.TotalCents)
            return Results.Conflict(new { error = "The proposal items no longer match its total." });

        var project = new Project
        {
            WorkspaceId = workspaceId,
            ClientId = client.Id,
            Name = proposal.Name,
            Status = "Discussion",
            BillingType = "Fixed",
            Currency = proposal.Currency,
            BudgetCents = proposal.TotalCents,
            Deadline = proposal.Deadline,
        };
        db.Projects.Add(project);
        db.ProjectMilestones.AddRange(items.Select(item => new ProjectMilestone
        {
            WorkspaceId = workspaceId,
            ProjectId = project.Id,
            Name = item.Name,
            AmountCents = item.AmountCents,
            DueOn = proposal.Deadline,
        }));
        proposal.ProjectId = project.Id;
        proposal.Status = "Converted";
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "proposal.converted", $"Proposal {proposal.Name} converted to a project");
        return Results.Created($"/api/projects/{project.Id}", project);
    }

    private static async Task<IResult> ListProjectsAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var query = VisibleProjects(db, user, workspaceId).AsNoTracking().OrderBy(project => project.Deadline);
        if (!IsExecutor(user)) return Results.Ok(await query.ToListAsync());
        return Results.Ok(await query.Select(project => new ExecutorProjectView(
            project.Id, project.ClientId,
            db.Clients.Where(client => client.Id == project.ClientId).Select(client => client.Name).FirstOrDefault() ?? string.Empty,
            project.Name, project.Status, project.BillingType, project.Deadline, project.CreatedAt)).ToListAsync());
    }

    private static async Task<IResult> CreateProjectAsync(ProjectRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var client = await db.Clients.FirstOrDefaultAsync(item => item.Id == request.ClientId && item.WorkspaceId == workspaceId);
        if (client is null) return Results.ValidationProblem(new Dictionary<string, string[]> { ["clientId"] = ["Client was not found in this workspace."] });
        if (request.BudgetCents < 0 || request.RateCents < 0 || request.HourLimit < 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["budgetCents"] = ["Amounts and hour limits cannot be negative."] });
        var project = new Project { WorkspaceId = workspaceId, ClientId = client.Id, Name = request.Name.Trim(), BillingType = request.BillingType, Status = "Discussion", Currency = request.Currency.ToUpperInvariant(), BudgetCents = request.BudgetCents, RateCents = request.RateCents, HourLimit = request.HourLimit, Deadline = request.Deadline };
        if (string.IsNullOrWhiteSpace(project.Name) || !new[] { "Hourly", "Fixed", "Retainer" }.Contains(project.BillingType) || project.Currency.Length != 3)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["Project name, supported billing type and currency are required."] });
        if (project.BillingType == "Retainer" && project.BudgetCents <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["budgetCents"] = ["A retainer needs a positive monthly amount."] });
        db.Projects.Add(project);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "project.created", $"Project {project.Name} created");
        return Results.Created($"/api/projects/{project.Id}", project);
    }

    private static async Task<IResult> ListExpensesAsync(
        DateOnly? from,
        DateOnly? to,
        string? category,
        ClaimsPrincipal user,
        IExpenseService expenses,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (from is not null && to is not null && from > to)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["dateRange"] = ["The start date must not be after the end date."] });
        if (!string.IsNullOrWhiteSpace(category) && !ExpenseCategories.All.Contains(category, StringComparer.Ordinal))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["category"] = ["Unsupported expense category."] });
        return Results.Ok(await expenses.ListAsync(workspaceId, from, to, category, cancellationToken));
    }

    private static async Task<IResult> CreateExpenseAsync(
        CreateExpenseRequest request,
        ClaimsPrincipal user,
        IExpenseService expenses,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(request.Category) || !ExpenseCategories.All.Contains(request.Category, StringComparer.Ordinal) ||
            request.AmountCents <= 0 || string.IsNullOrWhiteSpace(request.Currency) || request.Currency.Length != 3 ||
            !request.Currency.All(char.IsLetter) || request.SpentOn == default)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["expense"] = ["A description, supported category, positive amount, three-letter currency and expense date are required."] });

        var result = await expenses.CreateAsync(workspaceId, request, cancellationToken);
        if (result.Error == ExpenseCreationError.ProjectNotFound) return Results.NotFound();
        if (result.Error == ExpenseCreationError.CurrencyMismatch)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["currency"] = ["An expense linked to a project must use the project's currency."] });
        var expense = result.Expense!;
        return Results.Created($"/api/expenses/{expense.Id}", expense);
    }

    private static async Task<IResult> DeleteExpenseAsync(
        string id,
        ClaimsPrincipal user,
        IExpenseService expenses,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var deleted = await expenses.DeleteAsync(workspaceId, id, cancellationToken);
        return deleted is null ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> GetProjectAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId).AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (project is null) return Results.NotFound();
        if (!IsExecutor(user)) return Results.Ok(project);
        var clientName = await db.Clients.Where(client => client.Id == project.ClientId).Select(client => client.Name).SingleAsync();
        return Results.Ok(new ExecutorProjectView(project.Id, project.ClientId, clientName, project.Name, project.Status, project.BillingType, project.Deadline, project.CreatedAt));
    }

    private static async Task<IResult> UpdateProjectStatusAsync(string id, StatusRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (project is null) return Results.NotFound();
        if (!new[] { "Discussion", "InProgress", "InReview", "Completed", "Paid" }.Contains(request.Status))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["Unsupported project status."] });
        project.Status = request.Status;
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "project.status_changed", $"Project status changed to {request.Status}");
        return Results.Ok(project);
    }

    private static async Task<IResult> AssignProjectMemberAsync(string id, MemberRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        var member = await db.Users.FirstOrDefaultAsync(item => item.Id == request.UserId && item.WorkspaceId == workspaceId);
        if (project is null || member is null) return Results.NotFound();
        if (request.CostRateCents < 0 || request.ClientRateCents < 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["rates"] = ["Rates cannot be negative."] });
        var assignment = await db.ProjectMembers.FirstOrDefaultAsync(item => item.ProjectId == id && item.UserId == member.Id);
        if (assignment is null)
            db.ProjectMembers.Add(new ProjectMember { WorkspaceId = workspaceId, ProjectId = id, UserId = member.Id, CostRateCents = request.CostRateCents, ClientRateCents = request.ClientRateCents });
        else
        {
            assignment.CostRateCents = request.CostRateCents;
            assignment.ClientRateCents = request.ClientRateCents;
        }
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, id, "project.member_assigned", $"Assigned {DisplayName(member)} to {project.Name}");
        return Results.Ok(new { projectId = id, memberId = member.Id, request.CostRateCents, request.ClientRateCents });
    }

    private static async Task<IResult> ListProjectMembersAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (!await db.Projects.AnyAsync(project => project.Id == id && project.WorkspaceId == workspaceId))
            return Results.NotFound();

        var members = await db.ProjectMembers.AsNoTracking()
            .Where(assignment => assignment.ProjectId == id && assignment.WorkspaceId == workspaceId)
            .Join(db.Users.AsNoTracking(), assignment => assignment.UserId, member => member.Id,
                (assignment, member) => new
                {
                    userId = member.Id,
                    email = member.Email,
                    login = member.UserName,
                    firstName = member.FirstName,
                    lastName = member.LastName,
                    role = member.Role,
                    assignment.CostRateCents,
                    assignment.ClientRateCents,
                })
            .OrderBy(member => member.lastName)
            .ThenBy(member => member.firstName)
            .ToListAsync();
        return Results.Ok(members);
    }

    private static async Task<IResult> ListProjectMilestonesAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (project is null) return Results.NotFound();
        if (project.BillingType != "Fixed") return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["Milestones are only available for fixed-price projects."] });

        var milestones = await db.ProjectMilestones.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ProjectId == id)
            .OrderBy(item => item.CreatedAt)
            .ToListAsync();
        var milestoneIds = milestones.Select(item => item.Id).ToArray();
        var invoices = await db.Invoices.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.MilestoneId != null && milestoneIds.Contains(item.MilestoneId))
            .ToDictionaryAsync(item => item.MilestoneId!);
        return Results.Ok(milestones.Select(milestone =>
        {
            invoices.TryGetValue(milestone.Id, out var invoice);
            return new
            {
                milestone.Id,
                milestone.ProjectId,
                milestone.Name,
                milestone.AmountCents,
                status = invoice is null ? milestone.Status : invoice.Status == "Paid" ? "Paid" : "Invoiced",
                milestone.DueOn,
                invoiceId = invoice?.Id,
                invoiceNumber = invoice?.Number,
            };
        }));
    }

    private static async Task<IResult> CreateProjectMilestoneAsync(string id, MilestoneRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (project is null) return Results.NotFound();
        if (project.BillingType != "Fixed") return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["Milestones are only available for fixed-price projects."] });
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 160 || request.AmountCents <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["milestone"] = ["A name up to 160 characters and a positive amount are required."] });

        var allocatedCents = await db.ProjectMilestones
            .Where(item => item.WorkspaceId == workspaceId && item.ProjectId == id)
            .SumAsync(item => item.AmountCents);
        if (allocatedCents > project.BudgetCents || request.AmountCents > project.BudgetCents - allocatedCents)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["amountCents"] = ["Milestone amounts cannot exceed the project budget."] });

        var milestone = new ProjectMilestone
        {
            WorkspaceId = workspaceId,
            ProjectId = id,
            Name = request.Name.Trim(),
            AmountCents = request.AmountCents,
            DueOn = request.DueOn,
        };
        db.ProjectMilestones.Add(milestone);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, id, "milestone.created", $"Milestone {milestone.Name} created");
        return Results.Created($"/api/projects/{id}/milestones/{milestone.Id}", new
        {
            milestone.Id,
            milestone.ProjectId,
            milestone.Name,
            milestone.AmountCents,
            status = milestone.Status,
            milestone.DueOn,
            invoiceId = (string?)null,
            invoiceNumber = (string?)null,
        });
    }

    private static async Task<IResult> CompleteProjectMilestoneAsync(string id, string milestoneId, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var milestone = await db.ProjectMilestones.FirstOrDefaultAsync(item => item.Id == milestoneId && item.ProjectId == id && item.WorkspaceId == workspaceId);
        if (milestone is null) return Results.NotFound();
        if (milestone.Status != "Planned") return Results.Conflict(new { error = "Only planned milestones can be completed." });
        milestone.Status = "Completed";
        milestone.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, id, "milestone.completed", $"Milestone {milestone.Name} completed");
        return Results.Ok(new { milestone.Id, milestone.Status, milestone.CompletedAt });
    }

    private static async Task<IResult> CreateMilestoneInvoiceAsync(string id, string milestoneId, MilestoneInvoiceRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId && item.BillingType == "Fixed");
        var milestone = await db.ProjectMilestones.FirstOrDefaultAsync(item => item.Id == milestoneId && item.ProjectId == id && item.WorkspaceId == workspaceId);
        if (project is null || milestone is null) return Results.NotFound();
        if (milestone.Status != "Completed") return Results.Conflict(new { error = "Complete the milestone before creating its invoice." });
        if (await db.Invoices.AnyAsync(item => item.WorkspaceId == workspaceId && item.MilestoneId == milestone.Id))
            return Results.Conflict(new { error = "This milestone already has an invoice." });

        var client = await db.Clients.FirstOrDefaultAsync(item => item.Id == project.ClientId && item.WorkspaceId == workspaceId);
        if (client is null) return Results.NotFound();
        var workspace = await db.Workspaces.FirstAsync(item => item.Id == workspaceId);
        workspace.InvoiceCounter++;
        var invoice = new Invoice
        {
            WorkspaceId = workspaceId,
            ClientId = client.Id,
            ProjectId = project.Id,
            MilestoneId = milestone.Id,
            Number = $"INV-{DateTime.UtcNow.Year}-{workspace.InvoiceCounter:000}",
            TotalCents = milestone.AmountCents,
            Currency = project.Currency,
            IssuedOn = DateOnly.FromDateTime(DateTime.UtcNow),
            DueOn = request.DueOn,
        };
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "invoice.created", $"Invoice {invoice.Number} drafted for milestone {milestone.Name}");
        return Results.Created($"/api/invoices/{invoice.Id}", new
        {
            invoice.Id,
            invoice.Number,
            invoice.TotalCents,
            invoice.Currency,
            invoice.Status,
            invoice.DueOn,
            publicUrl = $"/api/public/invoices/{invoice.PublicToken}",
        });
    }

    private static async Task<IResult> ListRetainerPeriodsAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (project is null) return Results.NotFound();
        if (project.BillingType != "Retainer") return Results.ValidationProblem(new Dictionary<string, string[]> { ["project"] = ["Retainer periods are only available for retainer projects."] });
        return Results.Ok(await GetRetainerPeriodViewsAsync(db, workspaceId, project.Id));
    }

    private static async Task<IResult> EnsureCurrentRetainerPeriodAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId && item.BillingType == "Retainer");
        if (project is null) return Results.NotFound();
        if (project.BudgetCents <= 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["budgetCents"] = ["A retainer needs a positive monthly amount before billing can be generated."] });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var startOn = new DateOnly(today.Year, today.Month, 1);
        var existing = await db.RetainerPeriods.FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId && item.ProjectId == id && item.StartOn == startOn);
        if (existing is not null)
            return Results.Ok((await GetRetainerPeriodViewsAsync(db, workspaceId, id)).Single(period => period.Id == existing.Id));

        var endOn = startOn.AddMonths(1).AddDays(-1);
        var workspace = await db.Workspaces.FirstAsync(item => item.Id == workspaceId);
        workspace.InvoiceCounter++;
        var period = new RetainerPeriod
        {
            WorkspaceId = workspaceId,
            ProjectId = id,
            StartOn = startOn,
            EndOn = endOn,
            AmountCents = project.BudgetCents,
            HoursIncluded = project.HourLimit ?? 0,
        };
        var invoice = new Invoice
        {
            WorkspaceId = workspaceId,
            ClientId = project.ClientId,
            ProjectId = project.Id,
            RetainerPeriodId = period.Id,
            Number = $"INV-{DateTime.UtcNow.Year}-{workspace.InvoiceCounter:000}",
            TotalCents = period.AmountCents,
            Currency = project.Currency,
            IssuedOn = today,
            DueOn = endOn.AddDays(14),
        };
        db.RetainerPeriods.Add(period);
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "retainer.period_created", $"Retainer period {startOn:yyyy-MM} created");
        await LogAsync(db, workspaceId, project.Id, "invoice.created", $"Invoice {invoice.Number} drafted for retainer period");
        return Results.Created($"/api/projects/{id}/retainer-periods/{period.Id}", new RetainerPeriodView(
            period.Id, period.ProjectId, period.StartOn, period.EndOn, period.AmountCents,
            period.HoursIncluded, 0, invoice.Status, invoice.Id, invoice.Number));
    }

    private static async Task<IReadOnlyList<RetainerPeriodView>> GetRetainerPeriodViewsAsync(AppDbContext db, string workspaceId, string projectId)
    {
        var periods = await db.RetainerPeriods.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ProjectId == projectId)
            .OrderByDescending(item => item.StartOn)
            .ToListAsync();
        if (periods.Count == 0) return [];

        var periodIds = periods.Select(item => item.Id).ToArray();
        var invoices = await db.Invoices.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.RetainerPeriodId != null && periodIds.Contains(item.RetainerPeriodId))
            .ToDictionaryAsync(item => item.RetainerPeriodId!);
        var firstDate = periods.Min(item => item.StartOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var afterLastDate = periods.Max(item => item.EndOn).AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var timeEntries = await db.TimeEntries.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ProjectId == projectId && item.EndedAt != null && item.StartedAt >= firstDate && item.StartedAt < afterLastDate)
            .Select(item => new { item.StartedAt, item.Hours })
            .ToListAsync();

        return periods.Select(period =>
        {
            invoices.TryGetValue(period.Id, out var invoice);
            var start = period.StartOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var end = period.EndOn.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var hours = timeEntries.Where(entry => entry.StartedAt >= start && entry.StartedAt < end).Sum(entry => entry.Hours);
            return new RetainerPeriodView(
                period.Id, period.ProjectId, period.StartOn, period.EndOn, period.AmountCents,
                period.HoursIncluded, hours, invoice?.Status ?? "Draft", invoice?.Id, invoice?.Number);
        }).ToList();
    }

    private static async Task<IResult> ListTimeEntriesAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var entries = db.TimeEntries.Where(entry => entry.WorkspaceId == workspaceId);
        if (IsExecutor(user)) entries = entries.Where(entry => entry.UserId == UserId(user));
        var selected = await entries.AsNoTracking().OrderByDescending(entry => entry.StartedAt).Take(500).ToListAsync();
        if (IsExecutor(user))
            return Results.Ok(selected.Select(entry => new ExecutorTimeView(entry.Id, entry.ProjectId, entry.Description, entry.StartedAt, entry.EndedAt, entry.Hours, entry.IsConfirmed, entry.InvoiceId)));
        return Results.Ok(selected);
    }

    private static async Task<IResult> CreateTimeEntryAsync(TimeRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId).FirstOrDefaultAsync(item => item.Id == request.ProjectId);
        if (project is null) return Results.NotFound();
        if (request.Hours <= 0 || request.Hours > 24) return Results.ValidationProblem(new Dictionary<string, string[]> { ["hours"] = ["Hours must be greater than zero and no more than 24."] });
        var rateCents = IsExecutor(user)
            ? await db.ProjectMembers.Where(member => member.WorkspaceId == workspaceId && member.ProjectId == project.Id && member.UserId == UserId(user)).Select(member => member.ClientRateCents).SingleOrDefaultAsync()
            : project.RateCents;
        var entry = new TimeEntry { WorkspaceId = workspaceId, ProjectId = project.Id, UserId = UserId(user), Description = request.Description.Trim(), StartedAt = request.StartedAt?.ToUniversalTime() ?? DateTime.UtcNow.AddHours(-(double)request.Hours), EndedAt = DateTime.UtcNow, Hours = decimal.Round(request.Hours, 2), RateCents = rateCents, IsConfirmed = !IsExecutor(user) };
        db.TimeEntries.Add(entry);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "time.created", $"Recorded {entry.Hours} hours");
        return IsExecutor(user)
            ? Results.Created($"/api/time/{entry.Id}", new ExecutorTimeView(entry.Id, entry.ProjectId, entry.Description, entry.StartedAt, entry.EndedAt, entry.Hours, entry.IsConfirmed, entry.InvoiceId))
            : Results.Created($"/api/time/{entry.Id}", entry);
    }

    private static async Task<IResult> StartTimerAsync(TimerStartRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId).FirstOrDefaultAsync(item => item.Id == request.ProjectId);
        if (project is null) return Results.NotFound();
        var userId = UserId(user);
        if (await db.TimeEntries.AnyAsync(entry => entry.UserId == userId && entry.EndedAt == null))
            return Results.Conflict(new { error = "A timer is already running for this user." });
        var rateCents = IsExecutor(user)
            ? await db.ProjectMembers.Where(member => member.WorkspaceId == workspaceId && member.ProjectId == project.Id && member.UserId == userId).Select(member => member.ClientRateCents).SingleOrDefaultAsync()
            : project.RateCents;
        var entry = new TimeEntry { WorkspaceId = workspaceId, ProjectId = project.Id, UserId = userId, Description = request.Description.Trim(), StartedAt = DateTime.UtcNow, RateCents = rateCents, IsConfirmed = !IsExecutor(user) };
        db.TimeEntries.Add(entry);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, project.Id, "timer.started", $"Timer started for {project.Name}");
        return IsExecutor(user)
            ? Results.Created($"/api/time/{entry.Id}", new ExecutorTimeView(entry.Id, entry.ProjectId, entry.Description, entry.StartedAt, entry.EndedAt, entry.Hours, entry.IsConfirmed, entry.InvoiceId))
            : Results.Created($"/api/time/{entry.Id}", entry);
    }

    private static async Task<IResult> StopTimerAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var entry = await db.TimeEntries.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId && item.UserId == UserId(user) && item.EndedAt == null);
        if (entry is null) return Results.NotFound();
        entry.EndedAt = DateTime.UtcNow;
        entry.Hours = decimal.Round((decimal)(entry.EndedAt.Value - entry.StartedAt).TotalHours, 2, MidpointRounding.AwayFromZero);
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, entry.ProjectId, "timer.stopped", $"Timer stopped after {entry.Hours} hours");
        return IsExecutor(user)
            ? Results.Ok(new ExecutorTimeView(entry.Id, entry.ProjectId, entry.Description, entry.StartedAt, entry.EndedAt, entry.Hours, entry.IsConfirmed, entry.InvoiceId))
            : Results.Ok(entry);
    }

    private static async Task<IResult> ListInvoicesAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var invoices = await db.Invoices.AsNoTracking().Where(invoice => invoice.WorkspaceId == workspaceId).OrderByDescending(invoice => invoice.IssuedOn).ToListAsync();
        var payments = await db.Payments.AsNoTracking().Where(payment => payment.WorkspaceId == workspaceId).ToListAsync();
        return Results.Ok(invoices.Select(invoice => new InvoiceView(invoice, FinancialMath.RemainingCents(invoice.TotalCents, payments.Where(payment => payment.InvoiceId == invoice.Id).Select(payment => payment.AmountCents)), invoice.Status is "Sent" or "Partial" && invoice.DueOn < DateOnly.FromDateTime(DateTime.UtcNow))));
    }

    private static async Task<IResult> ListPaymentsAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var payments = await db.Payments.AsNoTracking()
            .Where(payment => payment.WorkspaceId == workspaceId)
            .OrderByDescending(payment => payment.PaidOn)
            .ToListAsync();
        return Results.Ok(payments);
    }

    private static async Task<IResult> CreateInvoiceAsync(InvoiceRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        Project? project = null;
        if (request.ProjectId is not null)
        {
            project = await db.Projects.FirstOrDefaultAsync(item => item.Id == request.ProjectId && item.WorkspaceId == workspaceId);
            if (project is null || project.ClientId != request.ClientId) return Results.NotFound();
        }
        var client = await db.Clients.FirstOrDefaultAsync(item => item.Id == request.ClientId && item.WorkspaceId == workspaceId);
        if (client is null) return Results.NotFound();
        var timeEntries = new List<TimeEntry>();
        var totalCents = request.TotalCents;
        if (request.TimeEntryIds is { Count: > 0 })
        {
            timeEntries = await db.TimeEntries.Where(entry => entry.WorkspaceId == workspaceId && request.TimeEntryIds.Contains(entry.Id) && entry.IsBillable && entry.IsConfirmed && entry.InvoiceId == null && entry.EndedAt != null).ToListAsync();
            if (timeEntries.Count != request.TimeEntryIds.Distinct().Count() || timeEntries.Any(entry => entry.ProjectId != project?.Id))
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["timeEntryIds"] = ["Choose only confirmed, uninvoiced time entries from this project."] });
            totalCents = FinancialMath.CalculateInvoiceCents(timeEntries.Select(entry => (entry.Hours, entry.RateCents)));
        }
        if (totalCents <= 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["totalCents"] = ["Invoice total must be positive."] });
        var workspace = await db.Workspaces.FirstAsync(item => item.Id == workspaceId);
        workspace.InvoiceCounter++;
        var year = DateTime.UtcNow.Year;
        var invoice = new Invoice { WorkspaceId = workspaceId, ClientId = client.Id, ProjectId = project?.Id, Number = $"INV-{year}-{workspace.InvoiceCounter:000}", TotalCents = totalCents, Currency = request.Currency.ToUpperInvariant(), IssuedOn = DateOnly.FromDateTime(DateTime.UtcNow), DueOn = request.DueOn };
        db.Invoices.Add(invoice);
        foreach (var entry in timeEntries) entry.InvoiceId = invoice.Id;
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, invoice.ProjectId, "invoice.created", $"Invoice {invoice.Number} drafted");
        return Results.Created($"/api/invoices/{invoice.Id}", new { invoice.Id, invoice.Number, invoice.TotalCents, invoice.Currency, invoice.Status, invoice.DueOn, publicUrl = $"/api/public/invoices/{invoice.PublicToken}" });
    }

    private static async Task<IResult> SendInvoiceAsync(string id, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var invoice = await db.Invoices.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (invoice is null) return Results.NotFound();
        if (invoice.Status != "Draft") return Results.Conflict(new { error = "Only draft invoices can be sent." });
        invoice.Status = "Sent";
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, invoice.ProjectId, "invoice.sent", $"Invoice {invoice.Number} sent");
        return Results.Ok(invoice);
    }

    private static async Task<IResult> AddPaymentAsync(string id, PaymentRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var invoice = await db.Invoices.FirstOrDefaultAsync(item => item.Id == id && item.WorkspaceId == workspaceId);
        if (invoice is null) return Results.NotFound();
        if (request.AmountCents <= 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["amountCents"] = ["Payment must be positive."] });
        var received = await db.Payments.Where(payment => payment.InvoiceId == invoice.Id).SumAsync(payment => (long?)payment.AmountCents) ?? 0;
        if (request.AmountCents > invoice.TotalCents - received)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["amountCents"] = ["Payment exceeds the invoice balance."] });
        db.Payments.Add(new Payment { WorkspaceId = workspaceId, InvoiceId = invoice.Id, AmountCents = request.AmountCents, Currency = invoice.Currency, PaidOn = request.PaidOn ?? DateOnly.FromDateTime(DateTime.UtcNow), Note = request.Note });
        invoice.Status = received + request.AmountCents >= invoice.TotalCents ? "Paid" : "Partial";
        if (invoice.ProjectId is not null && invoice.Status == "Paid")
        {
            var project = await db.Projects.FirstOrDefaultAsync(item => item.Id == invoice.ProjectId && item.WorkspaceId == workspaceId);
            if (project?.Status == "Completed")
            {
                var otherInvoices = await db.Invoices.Where(item => item.WorkspaceId == workspaceId && item.ProjectId == project.Id && item.Id != invoice.Id).Select(item => item.Id).ToListAsync();
                var outstanding = await db.Payments.Where(payment => payment.WorkspaceId == workspaceId && otherInvoices.Contains(payment.InvoiceId)).GroupBy(payment => payment.InvoiceId).Select(group => new { InvoiceId = group.Key, Paid = group.Sum(payment => payment.AmountCents) }).ToListAsync();
                var otherTotals = await db.Invoices.Where(item => otherInvoices.Contains(item.Id)).Select(item => new { item.Id, item.TotalCents }).ToListAsync();
                if (otherTotals.All(other => outstanding.FirstOrDefault(payment => payment.InvoiceId == other.Id)?.Paid >= other.TotalCents))
                    project.Status = "Paid";
            }
        }
        await db.SaveChangesAsync();
        await LogAsync(db, workspaceId, invoice.ProjectId, "payment.received", $"Payment received for {invoice.Number}");
        return Results.Ok(new { invoice.Id, invoice.Status, remainingCents = invoice.TotalCents - received - request.AmountCents });
    }

    private static async Task<IResult> DashboardAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var invoices = await db.Invoices.Where(invoice => invoice.WorkspaceId == workspaceId).ToListAsync();
        var payments = await db.Payments.Where(payment => payment.WorkspaceId == workspaceId).ToListAsync();
        var now = DateTime.UtcNow;
        var mondayOffset = ((int)now.DayOfWeek + 6) % 7;
        var weekStart = now.Date.AddDays(-mondayOffset);
        var periodStart = DateOnly.FromDateTime(now.AddDays(-30));
        var timeEntries = await db.TimeEntries.Where(entry => entry.WorkspaceId == workspaceId && entry.EndedAt != null && entry.StartedAt >= weekStart).ToListAsync();
        var periodEntries = await db.TimeEntries.Where(entry => entry.WorkspaceId == workspaceId && entry.EndedAt != null && entry.StartedAt >= now.AddDays(-30)).ToListAsync();
        var paidCents = payments.Where(payment => payment.PaidOn >= periodStart).Sum(payment => payment.AmountCents);
        var balanceByInvoice = invoices.Select(invoice => new { invoice, remaining = FinancialMath.RemainingCents(invoice.TotalCents, payments.Where(payment => payment.InvoiceId == invoice.Id).Select(payment => payment.AmountCents)) }).Where(item => item.invoice.Status is "Sent" or "Partial");
        var todayDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var expectedCents = balanceByInvoice.Where(item => item.invoice.DueOn >= todayDate).Sum(item => item.remaining);
        var overdueCents = balanceByInvoice.Where(item => item.invoice.DueOn < todayDate).Sum(item => item.remaining);
        var hours = timeEntries.Sum(entry => entry.Hours);
        var periodHours = periodEntries.Sum(entry => entry.Hours);
        var capacity = await db.Workspaces.Where(workspace => workspace.Id == workspaceId).Select(workspace => workspace.WeeklyCapacityHours).SingleAsync();
        var activity = await db.ActivityLog.AsNoTracking().Where(item => item.WorkspaceId == workspaceId).OrderByDescending(item => item.OccurredAt).Take(12).ToListAsync();
        return Results.Ok(new { incomeCents = paidCents, expectedCents, overdueCents, hours, effectiveRateCents = periodHours == 0 ? 0 : (long)(paidCents / periodHours), utilizationPercent = capacity == 0 ? 0 : Math.Min(100, (int)Math.Round((double)hours / capacity * 100)), activity });
    }

    private static async Task<IResult> ListTeamAsync(ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        return Results.Ok(await db.Users.AsNoTracking().Where(member => member.WorkspaceId == workspaceId)
            .Select(member => new { member.Id, member.Email, member.UserName, member.FirstName, member.LastName, member.Role })
            .ToListAsync());
    }

    private static async Task<IResult> UpdateTeamMemberAsync(
        string id,
        UpdateTeamMemberRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        UserManager<AppUser> users,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!user.IsInRole("Owner")) return Results.Forbid();

        var member = await db.Users.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (member is null) return Results.NotFound();
        if (member.Role == "Owner" || member.Id == UserId(user))
            return Results.Conflict(new { error = "Owner accounts cannot be managed from the team page." });

        if (string.IsNullOrWhiteSpace(request.Login) || request.Login.Trim().Length > 256)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["login"] = ["A login of up to 256 characters is required."] });
        var login = request.Login.Trim();

        var existingUser = await users.FindByNameAsync(login);
        if (existingUser is not null && existingUser.Id != member.Id)
            return Results.Conflict(new { error = "This login is already in use." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var loginResult = await users.SetUserNameAsync(member, login);
        if (!loginResult.Succeeded)
            return IdentityValidationProblem(loginResult);

        if (!string.IsNullOrEmpty(request.Password))
        {
            var resetToken = await users.GeneratePasswordResetTokenAsync(member);
            var passwordResult = await users.ResetPasswordAsync(member, resetToken, request.Password);
            if (!passwordResult.Succeeded)
                return IdentityValidationProblem(passwordResult);
        }

        var stampResult = await users.UpdateSecurityStampAsync(member);
        if (!stampResult.Succeeded)
            return IdentityValidationProblem(stampResult);

        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveTeamMemberAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        UserManager<AppUser> users,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!user.IsInRole("Owner")) return Results.Forbid();

        var member = await db.Users.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (member is null) return Results.NoContent();
        if (member.Role == "Owner" || member.Id == UserId(user))
            return Results.Conflict(new { error = "Owner accounts cannot be removed from the team page." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var loginResult = await users.SetUserNameAsync(member, $"removed-{member.Id}");
        if (!loginResult.Succeeded)
            return IdentityValidationProblem(loginResult);

        member.WorkspaceId = null;
        member.FirstName = string.Empty;
        member.LastName = string.Empty;
        member.Email = null;
        member.NormalizedEmail = null;
        member.EmailConfirmed = false;
        member.PhoneNumber = null;
        member.PhoneNumberConfirmed = false;
        member.SecurityStamp = Guid.NewGuid().ToString();
        var updateResult = await users.UpdateAsync(member);
        if (!updateResult.Succeeded)
            return IdentityValidationProblem(updateResult);

        var projectMemberships = await db.ProjectMembers
            .Where(item => item.WorkspaceId == workspaceId && item.UserId == member.Id)
            .ToListAsync(cancellationToken);
        db.ProjectMembers.RemoveRange(projectMemberships);

        var now = DateTime.UtcNow;
        var activeEntries = await db.TimeEntries
            .Where(item => item.WorkspaceId == workspaceId && item.UserId == member.Id && item.EndedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var entry in activeEntries)
        {
            entry.EndedAt = now;
            entry.Hours = decimal.Round((decimal)(now - entry.StartedAt).TotalHours, 2, MidpointRounding.AwayFromZero);
            db.ActivityLog.Add(new ActivityLog
            {
                WorkspaceId = workspaceId,
                ProjectId = entry.ProjectId,
                EventType = "timer.stopped",
                Summary = $"Timer stopped after {entry.Hours} hours",
                OccurredAt = now,
            });
        }

        db.ActivityLog.Add(new ActivityLog
        {
            WorkspaceId = workspaceId,
            EventType = "team.member_removed",
            Summary = "A team member was removed from the workspace.",
            OccurredAt = now,
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static IResult IdentityValidationProblem(IdentityResult result) =>
        Results.ValidationProblem(result.Errors
            .GroupBy(error => error.Code)
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray()));

    private static async Task<IResult> PublicInvoiceAsync(string token, AppDbContext db)
    {
        var invoice = await db.Invoices.FirstOrDefaultAsync(item => item.PublicToken == token);
        if (invoice is null || invoice.Status == "Draft") return Results.NotFound();
        if (invoice.ViewedAt is null)
        {
            invoice.ViewedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
        var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(item => item.Id == invoice.ClientId && item.WorkspaceId == invoice.WorkspaceId);
        if (client is null) return Results.NotFound();
        var payments = await db.Payments.Where(payment => payment.WorkspaceId == invoice.WorkspaceId && payment.InvoiceId == invoice.Id).SumAsync(payment => (long?)payment.AmountCents) ?? 0;
        return Results.Ok(new { invoice.Number, invoice.Status, invoice.TotalCents, invoice.Currency, invoice.IssuedOn, invoice.DueOn, client = client.Name, balanceCents = FinancialMath.RemainingCents(invoice.TotalCents, [payments]) });
    }

    private static async Task<IResult> InviteAsync(InviteRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!user.IsInRole("Owner")) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.Email) || request.Role is not ("Manager" or "Executor"))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["invite"] = ["A valid email and role are required."] });
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
        db.Invitations.Add(new Invitation { WorkspaceId = workspaceId, Email = request.Email.Trim().ToUpperInvariant(), Role = request.Role, TokenHash = tokenHash });
        await db.SaveChangesAsync();
        return Results.Accepted(value: new { message = "Invitation created. Deliver the token through a configured email provider.", token = rawToken });
    }

    private static async Task<IResult> ListMessagesAsync(string id, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId).AnyAsync(item => item.Id == id, cancellationToken);
        if (!project) return Results.NotFound();
        return Results.Ok(await db.ActivityLog.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ProjectId == id && item.EventType.StartsWith("chat."))
            .OrderBy(item => item.OccurredAt)
            .ToListAsync(cancellationToken));
    }

    private static async Task<IResult> CreateMessageAsync(
        string id,
        MessageRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        ITelegramBotApi telegramApi,
        IDataProtectionProvider protectionProvider,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!await VisibleProjects(db, user, workspaceId).AnyAsync(item => item.Id == id, cancellationToken)) return Results.NotFound();
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 4000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["message"] = ["Message must be between 1 and 4000 characters."] });
        var author = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue("login") ?? UserId(user);

        var botConfiguration = await db.TelegramBotConfigurations
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (botConfiguration is not null)
        {
            var link = await db.TelegramProjectLinks.FirstOrDefaultAsync(
                item => item.WorkspaceId == workspaceId && item.ProjectId == id,
                cancellationToken);
            if (link?.TelegramChatId is null)
                return Results.Conflict(new { error = "Connect this project to Telegram before sending client messages." });

            var protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);
            try
            {
                var token = protector.Unprotect(botConfiguration.ProtectedBotToken);
                await telegramApi.SendMessageAsync(token, link.TelegramChatId.Value, request.Message.Trim(), null, cancellationToken);
            }
            catch (TelegramBotApiException exception)
            {
                return Results.Problem(
                    statusCode: exception.StatusCode,
                    title: "Telegram message delivery failed.",
                    detail: exception.Message);
            }

            link.LastActivityAt = DateTime.UtcNow;
        }

        var activity = await LogAsync(db, workspaceId, id, "chat.message", $"{author}\u001f{request.Message.Trim()}", cancellationToken);
        return Results.Created($"/api/projects/{id}/messages/{activity.Id}", activity);
    }

    private static async Task<IResult> ListTelegramConversationsAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();

        var conversations = await db.TelegramConversations.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId)
            .OrderByDescending(item => item.LastMessageAt)
            .Select(item => new
            {
                item.Id,
                item.ClientId,
                item.TelegramUsername,
                item.Label,
                item.LastMessageAt,
                ClientName = db.Clients.Where(client => client.Id == item.ClientId && client.WorkspaceId == workspaceId)
                    .Select(client => client.Name)
                    .FirstOrDefault() ?? string.Empty,
                PhoneNumber = db.Clients.Where(client => client.Id == item.ClientId && client.WorkspaceId == workspaceId)
                    .Select(client => client.Phone)
                    .FirstOrDefault(),
                LastMessage = db.TelegramConversationMessages
                    .Where(message => message.ConversationId == item.Id && message.WorkspaceId == workspaceId)
                    .OrderByDescending(message => message.CreatedAt)
                    .ThenByDescending(message => message.Id)
                    .Select(message => message.Text)
                    .FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);

        return Results.Ok(conversations.Select(item => new TelegramConversationResponse(
            item.Id,
            item.ClientId,
            item.Label ?? (string.IsNullOrWhiteSpace(item.TelegramUsername) ? item.ClientName : $"@{item.TelegramUsername}"),
            item.Label,
            item.TelegramUsername,
            item.ClientName,
            item.PhoneNumber,
            item.LastMessage,
            new DateTimeOffset(item.LastMessageAt, TimeSpan.Zero))));
    }

    private static async Task<IResult> ListTelegramConversationMessagesAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var exists = await db.TelegramConversations.AsNoTracking()
            .AnyAsync(item => item.Id == id && item.WorkspaceId == workspaceId, cancellationToken);
        if (!exists) return Results.NotFound();

        var messages = await db.TelegramConversationMessages.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ConversationId == id)
            .OrderBy(item => item.CreatedAt)
            .ThenBy(item => item.Id)
            .Select(item => new TelegramConversationMessageResponse(
                item.Id,
                item.AuthorName,
                item.Text,
                item.MessageType,
                item.FileName,
                item.MimeType,
                item.FileSize,
                item.Caption,
                item.IsFromClient,
                new DateTimeOffset(item.CreatedAt, TimeSpan.Zero)))
            .ToListAsync(cancellationToken);
        return Results.Ok(messages);
    }

    private static async Task<IResult> CreateTelegramConversationMessageAsync(
        string id,
        MessageRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        ITelegramBotApi telegramApi,
        IDataProtectionProvider protectionProvider,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.Message) || request.Message.Length > 4000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["message"] = ["Message must be between 1 and 4000 characters."] });

        var conversation = await db.TelegramConversations.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (conversation is null) return Results.NotFound();
        var configuration = await db.TelegramBotConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is null)
            return Results.Conflict(new { error = "Configure a Telegram bot before replying to customers." });

        try
        {
            var protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);
            var token = protector.Unprotect(configuration.ProtectedBotToken);
            await telegramApi.SendMessageAsync(
                token,
                conversation.TelegramChatId,
                request.Message.Trim(),
                null,
                cancellationToken);
        }
        catch (TelegramBotApiException exception)
        {
            return Results.Problem(
                statusCode: exception.StatusCode,
                title: "Telegram message delivery failed.",
                detail: exception.Message);
        }

        var author = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue("login") ?? "CRM";
        var message = new TelegramConversationMessage
        {
            WorkspaceId = workspaceId,
            ConversationId = conversation.Id,
            AuthorName = author,
            Text = request.Message.Trim(),
            IsFromClient = false,
            CreatedAt = DateTime.UtcNow,
        };
        conversation.LastMessageAt = message.CreatedAt;
        db.TelegramConversationMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/telegram/conversations/{conversation.Id}/messages/{message.Id}",
            new TelegramConversationMessageResponse(
                message.Id,
                message.AuthorName,
                message.Text,
                message.MessageType,
                message.FileName,
                message.MimeType,
                message.FileSize,
                message.Caption,
                message.IsFromClient,
                new DateTimeOffset(message.CreatedAt, TimeSpan.Zero)));
    }

    private static async Task<IResult> DeleteTelegramConversationAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var conversation = await db.TelegramConversations.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId, cancellationToken);
        if (conversation is null) return Results.NotFound();
        db.TelegramConversationMessages.RemoveRange(
            db.TelegramConversationMessages.Where(item => item.ConversationId == id));
        db.TelegramConversations.Remove(conversation);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> ClearTelegramConversationHistoryAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var exists = await db.TelegramConversations.AsNoTracking()
            .AnyAsync(item => item.Id == id && item.WorkspaceId == workspaceId, cancellationToken);
        if (!exists) return Results.NotFound();
        db.TelegramConversationMessages.RemoveRange(
            db.TelegramConversationMessages.Where(item => item.ConversationId == id));
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateTelegramConversationMediaAsync(
        string id,
        HttpRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        ITelegramBotApi telegramApi,
        IDataProtectionProvider protectionProvider,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();

        var conversation = await db.TelegramConversations.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (conversation is null) return Results.NotFound();
        var configuration = await db.TelegramBotConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is null)
            return Results.Conflict(new { error = "Configure a Telegram bot before replying to customers." });

        var form = await request.ReadFormAsync(cancellationToken);
        var file = form.Files.GetFile("file");
        if (file is null || file.Length == 0)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["Select a non-empty file."] });
        if (file.Length > 20 * 1024 * 1024)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["file"] = ["The maximum file size is 20 MB."] });

        var caption = form["caption"].ToString().Trim();
        if (caption.Length > 1024)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["caption"] = ["Caption cannot exceed 1024 characters."] });

        var mimeType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var messageType = mimeType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
            ? "photo"
            : mimeType.StartsWith("audio/", StringComparison.OrdinalIgnoreCase)
                ? "voice"
                : "document";

        var mediaDirectory = Path.Combine(environment.ContentRootPath, "App_Data", "media");
        Directory.CreateDirectory(mediaDirectory);
        var storedName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName)}";
        var storedPath = Path.Combine(mediaDirectory, storedName);
        await using (var destination = File.Create(storedPath))
        await using (var source = file.OpenReadStream())
            await source.CopyToAsync(destination, cancellationToken);

        try
        {
            var protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);
            var token = protector.Unprotect(configuration.ProtectedBotToken);
            await using var source = File.OpenRead(storedPath);
            if (messageType == "photo")
                await telegramApi.SendPhotoAsync(token, conversation.TelegramChatId, source, file.FileName, string.IsNullOrWhiteSpace(caption) ? null : caption, cancellationToken);
            else if (messageType == "voice")
                await telegramApi.SendVoiceAsync(token, conversation.TelegramChatId, source, file.FileName, string.IsNullOrWhiteSpace(caption) ? null : caption, cancellationToken);
            else
                await telegramApi.SendDocumentAsync(token, conversation.TelegramChatId, source, file.FileName, mimeType, string.IsNullOrWhiteSpace(caption) ? null : caption, cancellationToken);
        }
        catch (TelegramBotApiException exception)
        {
            File.Delete(storedPath);
            return Results.Problem(statusCode: exception.StatusCode, title: "Telegram media delivery failed.", detail: exception.Message);
        }

        var author = user.FindFirstValue(ClaimTypes.Name) ?? user.FindFirstValue("login") ?? "CRM";
        var message = new TelegramConversationMessage
        {
            WorkspaceId = workspaceId,
            ConversationId = conversation.Id,
            AuthorName = author,
            Text = caption,
            MessageType = messageType,
            FileId = $"local:{storedName}",
            FileName = file.FileName,
            MimeType = mimeType,
            FileSize = file.Length,
            Caption = string.IsNullOrWhiteSpace(caption) ? null : caption,
            IsFromClient = false,
            CreatedAt = DateTime.UtcNow,
        };
        conversation.LastMessageAt = message.CreatedAt;
        db.TelegramConversationMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created(
            $"/api/telegram/conversations/{conversation.Id}/messages/{message.Id}",
            new TelegramConversationMessageResponse(
                message.Id,
                message.AuthorName,
                message.Text,
                message.MessageType,
                message.FileName,
                message.MimeType,
                message.FileSize,
                message.Caption,
                message.IsFromClient,
                new DateTimeOffset(message.CreatedAt, TimeSpan.Zero)));
    }

    private static async Task<IResult> DownloadTelegramConversationMediaAsync(
        string id,
        long messageId,
        ClaimsPrincipal user,
        AppDbContext db,
        ITelegramBotApi telegramApi,
        IDataProtectionProvider protectionProvider,
        IWebHostEnvironment environment,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();

        var message = await db.TelegramConversationMessages.AsNoTracking()
            .FirstOrDefaultAsync(item =>
                item.WorkspaceId == workspaceId &&
                item.ConversationId == id &&
                item.Id == messageId,
                cancellationToken);
        if (message is null || string.IsNullOrWhiteSpace(message.FileId))
            return Results.NotFound();

        if (message.FileId.StartsWith("local:", StringComparison.Ordinal))
        {
            var storedName = message.FileId["local:".Length..];
            var storedPath = Path.Combine(environment.ContentRootPath, "App_Data", "media", storedName);
            if (!File.Exists(storedPath)) return Results.NotFound();
            var stream = File.OpenRead(storedPath);
            return Results.File(stream, message.MimeType ?? "application/octet-stream", message.FileName);
        }

        var configuration = await db.TelegramBotConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is null) return Results.NotFound();
        try
        {
            var protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);
            var token = protector.Unprotect(configuration.ProtectedBotToken);
            var file = await telegramApi.GetFileAsync(token, message.FileId, cancellationToken);
            if (string.IsNullOrWhiteSpace(file.FilePath))
                return Results.NotFound();
            var bytes = await telegramApi.DownloadFileAsync(token, file.FilePath, cancellationToken);
            return Results.File(bytes, message.MimeType ?? "application/octet-stream", message.FileName);
        }
        catch (TelegramBotApiException)
        {
            return Results.Problem(statusCode: StatusCodes.Status502BadGateway, title: "Telegram media download failed.");
        }
    }

    private static async Task<IResult> UpdateTelegramConversationLabelAsync(
        string id,
        TelegramConversationLabelRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (request.Label is { } label && label.Trim().Length > 80)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["label"] = ["Chat labels cannot exceed 80 characters."] });

        var conversation = await db.TelegramConversations.FirstOrDefaultAsync(
            item => item.Id == id && item.WorkspaceId == workspaceId,
            cancellationToken);
        if (conversation is null) return Results.NotFound();
        conversation.Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim();
        await db.SaveChangesAsync(cancellationToken);

        var client = await db.Clients.AsNoTracking()
            .FirstAsync(item => item.Id == conversation.ClientId && item.WorkspaceId == workspaceId, cancellationToken);
        var lastMessage = await db.TelegramConversationMessages.AsNoTracking()
            .Where(item => item.WorkspaceId == workspaceId && item.ConversationId == conversation.Id)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Select(item => item.Text)
            .FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(new TelegramConversationResponse(
            conversation.Id,
            conversation.ClientId,
            conversation.Label ?? (string.IsNullOrWhiteSpace(conversation.TelegramUsername) ? client.Name : $"@{conversation.TelegramUsername}"),
            conversation.Label,
            conversation.TelegramUsername,
            client.Name,
            client.Phone,
            lastMessage,
            new DateTimeOffset(conversation.LastMessageAt, TimeSpan.Zero)));
    }

    private static async Task<IResult> GetTelegramBotStatusAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var configuration = await db.TelegramBotConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        return Results.Ok(new TelegramBotStatusResponse(
            configuration is not null,
            configuration?.BotUsername));
    }

    private static async Task<IResult> ConfigureTelegramBotAsync(
        ConfigureTelegramBotRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        ITelegramBotApi telegramApi,
        IDataProtectionProvider protectionProvider,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!user.IsInRole("Owner")) return Results.Forbid();
        if (string.IsNullOrWhiteSpace(request.BotToken) || request.BotToken.Length > 256)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["botToken"] = ["A valid Telegram bot token of at most 256 characters is required."] });

        var token = request.BotToken.Trim();
        TelegramBotIdentity identity;
        TelegramWebhookInfo webhookInfo;
        try
        {
            identity = await telegramApi.GetBotIdentityAsync(token, cancellationToken);
            webhookInfo = await telegramApi.GetWebhookInfoAsync(token, cancellationToken);
        }
        catch (TelegramBotApiException exception)
        {
            return Results.Problem(statusCode: exception.StatusCode, title: "Telegram bot validation failed.", detail: exception.Message);
        }
        catch (HttpRequestException)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Telegram bot validation failed.",
                detail: "Telegram API is unavailable. Try again later.");
        }

        if (string.IsNullOrWhiteSpace(identity.Username) ||
            identity.Username.Length is < 5 or > 32 ||
            identity.Username.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["botToken"] = ["Telegram did not return a bot username."] });
        if (!string.IsNullOrWhiteSpace(webhookInfo.Url))
            return Results.Conflict(new { error = "This bot has a webhook configured. Disable it in Telegram before using local polling." });

        var botUsername = identity.Username.TrimStart('@');
        if (await db.TelegramBotConfigurations.AnyAsync(
            item => item.WorkspaceId != workspaceId && item.BotUsername == botUsername,
            cancellationToken))
            return Results.Conflict(new { error = "This Telegram bot is already connected to another workspace." });

        var protector = protectionProvider.CreateProtector(TelegramTokenProtection.Purpose);
        var configuration = await db.TelegramBotConfigurations
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is null)
        {
            configuration = new TelegramBotConfiguration { WorkspaceId = workspaceId };
            db.TelegramBotConfigurations.Add(configuration);
        }
        else if (!string.Equals(protector.Unprotect(configuration.ProtectedBotToken), token, StringComparison.Ordinal))
        {
            configuration.LastUpdateId = 0;
        }

        configuration.ProtectedBotToken = protector.Protect(token);
        configuration.BotUsername = botUsername;
        configuration.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new TelegramBotStatusResponse(true, configuration.BotUsername));
    }

    private static async Task<IResult> RemoveTelegramBotAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!user.IsInRole("Owner")) return Results.Forbid();
        var configuration = await db.TelegramBotConfigurations
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (configuration is not null)
        {
            db.TelegramBotConfigurations.Remove(configuration);
            await db.SaveChangesAsync(cancellationToken);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> GetProjectTelegramStatusAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (project is null) return Results.NotFound();

        var isBotConfigured = await db.TelegramBotConfigurations.AsNoTracking()
            .AnyAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        var link = await db.TelegramProjectLinks.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId && item.ProjectId == id, cancellationToken);
        return Results.Ok(new ProjectTelegramStatusResponse(
            isBotConfigured,
            link?.TelegramChatId is not null,
            link?.LinkedAt is DateTime linkedAt ? new DateTimeOffset(linkedAt, TimeSpan.Zero) : null));
    }

    private static async Task<IResult> CreateProjectTelegramLinkAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        var project = await VisibleProjects(db, user, workspaceId)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (project is null) return Results.NotFound();

        var botConfiguration = await db.TelegramBotConfigurations.AsNoTracking()
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId, cancellationToken);
        if (botConfiguration is null)
            return Results.Conflict(new { error = "Configure a Telegram bot for this workspace first." });

        var link = await db.TelegramProjectLinks
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId && item.ProjectId == id, cancellationToken);
        if (link?.TelegramChatId is not null)
            return Results.Conflict(new { error = "This project is already connected to Telegram." });

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
        var expiresAt = DateTime.UtcNow.AddMinutes(30);
        if (link is null)
        {
            link = new TelegramProjectLink
            {
                WorkspaceId = workspaceId,
                ProjectId = id,
            };
            db.TelegramProjectLinks.Add(link);
        }
        link.LinkTokenHash = tokenHash;
        link.ExpiresAt = expiresAt;
        link.TelegramChatId = null;
        link.LinkedAt = null;
        link.LastActivityAt = null;
        await db.SaveChangesAsync(cancellationToken);

        return Results.Ok(new TelegramConnectLinkResponse(
            $"https://t.me/{botConfiguration.BotUsername}?start={rawToken}",
            new DateTimeOffset(expiresAt, TimeSpan.Zero)));
    }

    private static async Task<IResult> RemoveProjectTelegramLinkAsync(
        string id,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var workspaceId = WorkspaceId(user);
        if (workspaceId is null) return Results.Forbid();
        if (!CanManage(user)) return Results.Forbid();
        if (!await VisibleProjects(db, user, workspaceId).AnyAsync(item => item.Id == id, cancellationToken))
            return Results.NotFound();
        var link = await db.TelegramProjectLinks
            .FirstOrDefaultAsync(item => item.WorkspaceId == workspaceId && item.ProjectId == id, cancellationToken);
        if (link is not null)
        {
            db.TelegramProjectLinks.Remove(link);
            await db.SaveChangesAsync(cancellationToken);
        }
        return Results.NoContent();
    }

    private static async Task<ActivityLog> LogAsync(
        AppDbContext db,
        string workspaceId,
        string? projectId,
        string type,
        string summary,
        CancellationToken cancellationToken = default)
    {
        var activity = new ActivityLog { WorkspaceId = workspaceId, ProjectId = projectId, EventType = type, Summary = summary, OccurredAt = DateTime.UtcNow };
        db.ActivityLog.Add(activity);
        await db.SaveChangesAsync(cancellationToken);
        return activity;
    }

    private sealed record RegisterRequest(string Login, string FirstName, string LastName, string Password, string WorkspaceName);
    private sealed record LoginRequest(string Login, string Password);
    private sealed record AcceptInvitationRequest(string Email, string Login, string FirstName, string LastName, string Password, string Token);
    private sealed record AuthResponse(string AccessToken, string UserId, string Login, string FirstName, string LastName, string? Email, string Role);
    private sealed record ClientRequest(string Name, string? Company, string? Email, string Currency = "USD", string? Phone = null);
    private sealed record ProposalRequest(string ClientId, string Name, string Currency, DateOnly? Deadline, IReadOnlyList<ProposalItemRequest> Items);
    private sealed record ProposalItemRequest(string Name, decimal Quantity, long UnitPriceCents);
    private sealed record ProposalStatusRequest(string Status);
    private sealed record ProposalItemView(string Id, string Name, int SortOrder, decimal Quantity, long UnitPriceCents, long AmountCents);
    private sealed record ProposalView(string Id, string ClientId, string ClientName, string? ProjectId, string Name, string Status, string Currency, long TotalCents, DateOnly? Deadline, DateTime CreatedAt, IReadOnlyList<ProposalItemView> Items);
    private sealed record ProjectRequest(string Name, string ClientId, string BillingType, string Currency, long BudgetCents, long RateCents, decimal? HourLimit, DateOnly? Deadline);
    private sealed record StatusRequest(string Status);
    private sealed record MemberRequest(string UserId, long CostRateCents, long ClientRateCents);
    private sealed record MilestoneRequest(string Name, long AmountCents, DateOnly? DueOn);
    private sealed record MilestoneInvoiceRequest(DateOnly DueOn);
    private sealed record RetainerPeriodView(string Id, string ProjectId, DateOnly StartOn, DateOnly EndOn, long AmountCents, decimal HoursIncluded, decimal HoursLogged, string Status, string? InvoiceId, string? InvoiceNumber);
    private sealed record TimeRequest(string ProjectId, string Description, decimal Hours, DateTime? StartedAt);
    private sealed record TimerStartRequest(string ProjectId, string Description);
    private sealed record InvoiceRequest(string ClientId, string? ProjectId, long TotalCents, string Currency, DateOnly DueOn, IReadOnlyList<string>? TimeEntryIds = null);
    private sealed record PaymentRequest(long AmountCents, DateOnly? PaidOn, string? Note);
    private sealed record InviteRequest(string Email, string Role);
    /// <summary>Credentials to update for a workspace team member.</summary>
    private sealed record UpdateTeamMemberRequest(string Login, string? Password);
    private sealed record MessageRequest(string Message);
    private sealed record ConfigureTelegramBotRequest(string BotToken);
    private sealed record TelegramBotStatusResponse(bool IsConfigured, string? BotUsername);
    private sealed record ProjectTelegramStatusResponse(bool IsBotConfigured, bool IsLinked, DateTimeOffset? LinkedAt);
    private sealed record TelegramConnectLinkResponse(string StartUrl, DateTimeOffset ExpiresAt);
    private sealed record TelegramConversationResponse(
        string Id,
        string ClientId,
        string Title,
        string? Label,
        string? TelegramUsername,
        string ClientName,
        string? PhoneNumber,
        string? LastMessage,
        DateTimeOffset LastMessageAt);
    private sealed record TelegramConversationMessageResponse(
        long Id,
        string AuthorName,
        string Text,
        string MessageType,
        string? FileName,
        string? MimeType,
        long? FileSize,
        string? Caption,
        bool IsFromClient,
        DateTimeOffset CreatedAt);
    private sealed record TelegramConversationLabelRequest(string? Label);
    private sealed record InvoiceView(Invoice Invoice, long BalanceCents, bool IsOverdue);
    private sealed record ExecutorProjectView(string Id, string ClientId, string ClientName, string Name, string Status, string BillingType, DateOnly? Deadline, DateTime CreatedAt);
    private sealed record ExecutorTimeView(string Id, string ProjectId, string Description, DateTime StartedAt, DateTime? EndedAt, decimal Hours, bool IsConfirmed, string? InvoiceId);
}
