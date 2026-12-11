using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using PokerLibrary;
using PokerLibrary.BalanceTopUp;
using PokerLibrary.Data;
using PokerLibrary.Enums;
using PokerLibrary.LinkedListForControlQuPlayer;
using System.Security.Claims;
namespace WebPoker.Controllers;
public class BalanceController : ControllerBase
{
    private readonly PlayersLinkedList _playerQueue;
    private readonly IMemoryCache _cache;
    private readonly BettingRound _bettingRound;
    public BalanceController(PlayersLinkedList playerQueue, IMemoryCache cache, BettingRound bettingRound)
    {
        _playerQueue = playerQueue;
        _cache = cache;
        _bettingRound = bettingRound;
    }
    private async Task<(Table?, HandStage?, string?)> GetTableAndStage(int handId)
    {
        HandStage? stage = _cache.Get<HandStage?>($"HandStage_{handId}");
        if (stage is null)
            return (null, null, "Hand Stage not found");

        var (tableId, error) = await DbManager.GetTableIdByHandId(handId);
        if (error is not null)
            return (null, null, "No Table");

        Table? table = await new Context().table.FindAsync(tableId);
        if (tableId is 0)
            return (null, null, "No table");

        return (table, stage, null);

    }

    [HttpPost("{handId:id}/AppBalance")]
    public async Task<IActionResult> AppBalance
        ([FromQuery] decimal pay, int handId, [FromBody] PokerLibrary.Player player, [FromQuery] string cardName)
    {
        var (table, handStage, error) = await GetTableAndStage(handId);
        if (error is not null)
            return BadRequest(error);

        var payCard = BalanceTo_Up.ObjectForBalanceCard(cardName, player);
        if (payCard is null)
            return BadRequest("NO Card");

        payCard.Pay(pay);

        return Ok();
    }

    [Authorize]
    [HttpPost("{playerId:int}/removeMoney")]
    public async Task<IActionResult> RemoveMoney(int playerId, [FromQuery] decimal money)
    {
            if (money is 0 or < 0)
            return NotFound("NO Money");

         string? error = await DbManager.RemoveMoneyFromBalanceFromDb(playerId, money);
        if (error is not null)
            return BadRequest(error);

        return Ok();
    }

    [HttpGet("{playerId:int}/MyBalance")]
    public async Task<IActionResult> MyBalance(int playerId)
    {

        var (player, error) = await DbManager.SearchPlayerById(playerId);
        if (error is not null)
            return BadRequest("No Player");

        return Ok(player?.balance);
    }
}

