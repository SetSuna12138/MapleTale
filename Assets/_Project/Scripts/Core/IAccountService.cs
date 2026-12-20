using System.Collections.Generic;
using System.Threading.Tasks;

namespace Game.Core
{
    public sealed class CharacterSummary
    {
        public string Id { get; }
        public string Name { get; }
        public string SaveKey { get; }
        public string Profession { get; }
        public int Level { get; }

        public CharacterSummary(string id, string name, string key, string profession, int level)
        {
            Id = id;
            Name = name;
            SaveKey = key;
            Profession = profession;
            Level = level;
        }
    }

    public interface IAccountService
    {
        string Username { get; }
        CharacterSummary Selected { get; }
        Task RegisterAsync(string username, string password);
        Task LoginAsync(string username, string password);
        void Logout();
        bool IsFirstCharacter();
        List<CharacterSummary> Characters();
        void CreateCharacter(string name);
        void Select(string id);
    }
}
