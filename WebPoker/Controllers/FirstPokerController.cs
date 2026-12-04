using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel;
using PokerLibrary;
using PokerLibrary.Data;
using WebPoker.DataBaseContext;
using WebPoker.Models;
using WebPoker.PatchRequests;
using WebPoker.PostRecord;
namespace WebPoker.Controllers
{
    [Route("api/player")]
    [ApiController]
    public class FirstPokerController : ControllerBase
    {
        public FirstPokerController(PokerDbContext context)
        {
            _context = context;
        }
        private readonly PokerDbContext _context;
        [HttpGet("list")]
        public async Task<IActionResult> GetPlayers()
        {
            var players = await PokerLibrary.Data.DbManager.GetAllPlayer();
            var result = players.Select(player => new
            {
                Id = player.id,
                player.FirstName,
                player.LastName,
                Balance = player.balance,
            }).ToList();
            return Ok(result);
        }
        [HttpGet("list/{id:int}")]
        public async Task<IActionResult> SearchPlayerById(int id)
        {

            var (player, error) = await PokerLibrary.Data.DbManager.SearchPlayerById(id);
            if (player is null)
                return NotFound(error);

            return Ok(new
            {
                Id = player.id,
                player.FirstName,
                player.LastName,
                Balance = player.balance,
            });
        }

        [HttpPost]
        public async Task<IActionResult> CreatePlayer([FromBody] Request request)
        {
            if (string.IsNullOrWhiteSpace(request.Nickname) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Invalid Nickname or Password");
            var player = new WebPoker.Models.Player()
            {
                Nickname = request.Nickname.Trim()
            };

            var hasher = new PasswordHasher<WebPoker.Models.Player>();
            player.Password = hasher.HashPassword(player, request.Password);
            _context.Players.Add(player);
            await _context.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, new
            {
                player.Id,
                player.Nickname,
                player.Balance
            });
        }

        [HttpDelete("list/{id:int}")]
        public async Task<IActionResult> DeletePlayer(int id)
        {
            if (await PokerLibrary.Data.DbManager.RemovePlayerFromDb(id))
                return NoContent();

            return NotFound();
        }

        [HttpPatch("{id:int}/nickname")]
        public async Task<IActionResult> ChangeNickname(
            [FromRoute] int id,
            [FromBody] NicknamePatch request)
        {
            if (string.IsNullOrWhiteSpace(request.NewNickname))
                return BadRequest("Enter a nickname.");

            var player = await _context.Players.FindAsync(id);
            if (player == null)
                return NotFound();

            player.Nickname = request.NewNickname.Trim();
            await _context.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("{id:int}/password")]
        public async Task<IActionResult> ChangePassword(
            [FromRoute] int id,
            [FromBody] PasswordPatch request)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
            {
                return BadRequest("Enter both the current and new passwords.");
            }

            var player = await _context.Players.FindAsync(id);
            if (player is null)
                return NotFound();

            var hasher = new PasswordHasher<WebPoker.Models.Player>();
            var storedHash = player.Password;

            if (string.IsNullOrEmpty(storedHash) ||
                hasher.VerifyHashedPassword(player, storedHash, request.CurrentPassword)
                    == PasswordVerificationResult.Failed)
            {
                return BadRequest("Invalid password");
            }

            player.Password = hasher.HashPassword(player, request.NewPassword);
            await _context.SaveChangesAsync();

            return NoContent();
        }


    }
}