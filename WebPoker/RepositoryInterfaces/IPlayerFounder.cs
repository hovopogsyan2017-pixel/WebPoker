namespace WebPoker.RepositoryInterfaces;
using WebPoker.Models;
public interface IPlayerFounder
{
    Task<Player?> FindByNicknameAsync(string nickname);
}
