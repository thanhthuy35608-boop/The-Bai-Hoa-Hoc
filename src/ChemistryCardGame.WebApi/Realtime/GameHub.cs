using System.Security.Claims;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChemistryCardGame.WebApi.Realtime;

[Authorize]
public sealed class GameHub : Hub
{
    private readonly MatchOrchestratorService _matches;
    private readonly RoomAndMatchmakingService _rooms;

    public GameHub(MatchOrchestratorService matches, RoomAndMatchmakingService rooms)
    {
        _matches = matches;
        _rooms = rooms;
    }

    public override async Task OnConnectedAsync()
    {
        var playerId = GetPlayerId();
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(playerId));
        _matches.UpdatePlayerConnection(playerId, isConnected: true);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var playerId = GetPlayerId();
        _matches.UpdatePlayerConnection(playerId, isConnected: false);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinRoomChannel(string roomCode)
    {
        var code = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        await Groups.AddToGroupAsync(Context.ConnectionId, RoomGroup(code));
        var room = _rooms.GetRoom(code);
        await Clients.Caller.SendAsync("RoomUpdated", room);
    }

    public Task LeaveRoomChannel(string roomCode)
    {
        var code = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, RoomGroup(code));
    }

    public async Task JoinMatchChannel(Guid matchId)
    {
        var playerId = GetPlayerId();
        var snapshot = await _matches.GetSnapshotAsync(matchId, playerId);
        await Groups.AddToGroupAsync(Context.ConnectionId, MatchGroup(matchId));
        await Clients.Caller.SendAsync("MatchSnapshot", snapshot);
    }

    public async Task<MatchSnapshotDto> SubmitMatchCommand(Guid matchId, CommandRequestDto command)
    {
        var playerId = GetPlayerId();
        return await _matches.SubmitCommandAsync(matchId, playerId, command);
    }

    public Task<MatchSnapshotDto> ResyncMatch(Guid matchId)
    {
        var playerId = GetPlayerId();
        return _matches.GetSnapshotAsync(matchId, playerId);
    }

    private Guid GetPlayerId()
    {
        var raw = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? Context.User?.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var id))
            throw new UnauthorizedMatchActionException("Token người chơi không hợp lệ.");
        return id;
    }

    public static string UserGroup(Guid playerId) => $"user:{playerId:N}";
    public static string RoomGroup(string roomCode) => $"room:{roomCode.Trim().ToUpperInvariant()}";
    public static string MatchGroup(Guid matchId) => $"match:{matchId:N}";
}

/// <summary>
/// Adapter TV2 chuyển phát MatchSnapshot riêng tư theo từng PlayerId và lắng nghe Domain Event từ TV1 (Observer).
/// </summary>
public sealed class SignalRMatchNotifier : IRealtimeMatchNotifier, IMatchObserver
{
    private readonly IHubContext<GameHub> _hub;

    public SignalRMatchNotifier(IHubContext<GameHub> hub)
    {
        _hub = hub;
    }

    public async Task NotifyMatchUpdatedAsync(
        Guid matchId,
        Guid player1Id,
        Guid player2Id,
        MatchSnapshotDto p1Snapshot,
        MatchSnapshotDto p2Snapshot,
        CancellationToken ct = default)
    {
        await _hub.Clients.Group(GameHub.UserGroup(player1Id)).SendAsync("MatchSnapshot", p1Snapshot, ct);
        await _hub.Clients.Group(GameHub.UserGroup(player2Id)).SendAsync("MatchSnapshot", p2Snapshot, ct);
    }

    public Task NotifyRoomUpdatedAsync(RoomSnapshotDto room, CancellationToken ct = default) =>
        _hub.Clients.Group(GameHub.RoomGroup(room.RoomCode)).SendAsync("RoomUpdated", room, ct);

    public Task NotifyMatchFoundAsync(Guid playerId, RoomSnapshotDto room, Guid matchId, CancellationToken ct = default) =>
        _hub.Clients.Group(GameHub.UserGroup(playerId)).SendAsync("MatchFound", new { room, matchId }, ct);

    public void OnGameEvent(IGameEvent gameEvent)
    {
        // Đẩy log sự kiện miền thời gian thực tới kênh trận đấu cho hiệu ứng HUD/Audio
        _ = _hub.Clients.Group(GameHub.MatchGroup(gameEvent.MatchId)).SendAsync("GameEvent", new
        {
            gameEvent.EventId,
            gameEvent.MatchId,
            gameEvent.EventType,
            gameEvent.SummaryVi,
            gameEvent.OccurredAtUtc
        });
    }
}

public sealed class MatchTimeoutBackgroundService : BackgroundService
{
    private readonly MatchOrchestratorService _matches;
    private readonly RoomAndMatchmakingService _rooms;
    private readonly ILogger<MatchTimeoutBackgroundService> _logger;

    public MatchTimeoutBackgroundService(
        MatchOrchestratorService matches,
        RoomAndMatchmakingService rooms,
        ILogger<MatchTimeoutBackgroundService> logger)
    {
        _matches = matches;
        _rooms = rooms;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await _rooms.TryMatchQueuePairsAsync(stoppingToken);
                await _matches.TickActiveMatchesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in MatchTimeoutBackgroundService tick");
            }
        }
    }
}
