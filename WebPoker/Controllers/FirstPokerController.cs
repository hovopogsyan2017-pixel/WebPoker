using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WebPoker.Models;
using WebPoker.PatchRequests;
using WebPoker.PostRecord;
using WebPoker.Repository;
using WebPoker.RepositoryInterfaces;
using WebPoker.LogInRequest;
using Microsoft.AspNetCore.Authorization;
namespace WebPoker.Controllers
{
    [Route("api/player")]
    [ApiController]
    [Authorize]
    public class FirstPokerController : ControllerBase
    {
        private readonly IRepositoryReader<PlayerResponse> _reader;
        private readonly IPlayerCreator _creator;
        private readonly IPlayerUpdater _updater;
        private readonly IPlayerDeleter _deleter;
        private readonly IPlayerFounder _founder;

        public FirstPokerController(
            IRepositoryReader<PlayerResponse> reader,
            IPlayerCreator creator,
            IPlayerUpdater updater,
            IPlayerFounder founder,
            IPlayerDeleter deleter)
        {
            _reader = reader;
            _creator = creator;
            _updater = updater;
            _deleter = deleter;
            _founder = founder;
        }

        [HttpGet]
        public async Task<IActionResult> GetPlayers()
        {
            var players = await _reader.GetAllAsync();
            return Ok(players);
        }

        [HttpPost]
        public async Task<IActionResult> SignUp([FromBody] Request request)
        {
            if (string.IsNullOrWhiteSpace(request.Nickname) ||
                string.IsNullOrWhiteSpace(request.Password))
                    return BadRequest("Invalid Nickname or Password");
            
            var players = await _reader.GetAllAsync();
            if(players.Any(p => p.Nickname.Equals(request.Nickname.Trim(), StringComparison.Ordinal)))
                return BadRequest("Nickname already exists.");

            var player = new Player
            {
                Nickname = request.Nickname.Trim()
            };

            var hasher = new PasswordHasher<Player>();
            player.Password = hasher.HashPassword(player, request.Password);

            var createdPlayer = await _creator.CreateAsync(player);
            return StatusCode(StatusCodes.Status201Created, createdPlayer);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeletePlayer(int id)
        {
            if (!await _deleter.DeleteAsync(id))
                return NotFound();

            return NoContent();
        }

        [HttpPatch("{id:int}/nickname")]
        public async Task<IActionResult> ChangeNickname(
            [FromRoute] int id,
            [FromBody] NicknamePatch request)
        {
            if (string.IsNullOrWhiteSpace(request.NewNickname))
                return BadRequest("Enter a nickname.");

            var player = await _updater.FindForUpdateAsync(id);
            if (player is null)
                return NotFound();

            var players = await _reader.GetAllAsync();
            if(players.Any(p => p.Nickname.Equals(request.NewNickname.Trim(), StringComparison.Ordinal)))
                return BadRequest("Nickname already exists.");

            player.Nickname = request.NewNickname.Trim();
            await _updater.SaveChangesAsync();

            return NoContent();
        }

        
        [HttpPatch("{id:int}/password")]
        public async Task<IActionResult> ChangePassword(
            [FromRoute] int id,
            [FromBody] PasswordPatch request)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPassword) ||
                string.IsNullOrWhiteSpace(request.NewPassword))
                return BadRequest("Enter both the current and new passwords.");

            var player = await _updater.FindForUpdateAsync(id);
            if (player is null)
                return NotFound();

            var hasher = new PasswordHasher<Player>();
            var storedHash = player.Password;

            if (string.IsNullOrEmpty(storedHash) ||
                hasher.VerifyHashedPassword(player, storedHash, request.CurrentPassword)
                    == PasswordVerificationResult.Failed)
                return BadRequest("Invalid password");

            player.Password = hasher.HashPassword(player, request.NewPassword);
            await _updater.SaveChangesAsync();

            return NoContent();
        }

        [AllowAnonymous]
        public async Task<IActionResult> LogIn([FromBody] LogInRecord request)
        {
            var player = await _founder.FindByNicknameAsync(request.Nickname);
            var hasher = new PasswordHasher<Player>();
            var storedHash = player.Password;

            if(player is null)
                return NotFound("Player does not exist, create an account first.");

            if(string.IsNullOrEmpty(storedHash) ||
                hasher.VerifyHashedPassword(player, storedHash, request.Password)
                    == PasswordVerificationResult.Failed)
                return BadRequest("Invalid password");
            
            if(player.AccountStatus == AccountStatus.Blocked)
                return StatusCode(StatusCodes.Status403Forbidden, "Your account is blocked. Please contact support.");

            return Ok(new { player.Id, player.Nickname, player.Balance });
        }

    }
}