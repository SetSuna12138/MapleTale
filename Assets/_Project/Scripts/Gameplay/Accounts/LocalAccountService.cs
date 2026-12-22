using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Game.Core;
using Game.Gameplay.Combat;
using static Game.Gameplay.Inventory.SqliteConnection;

namespace Game.Gameplay.Inventory
{
    public sealed class LocalAccountService : IAccountService
    {
        private const int Iterations = 600000;
        private readonly string _path;
        public CharacterPreferences Preferences { get; }
        private string _account;
        public string Username { get; private set; }
        public CharacterSummary Selected { get; private set; }
        public BestiaryProgress Journal { get; }

        public LocalAccountService(string path)
        {
            _path = path;
            Journal = new BestiaryProgress(_ => 0, (enemy, stage) => SaveDiscovery(enemy, stage, 0),
                null, (enemy, stage) => SaveDiscovery(enemy, stage, stage));
            Journal.SwitchCharacter(null);
            Preferences = new CharacterPreferences(path);
        }

        private SqliteConnection Open() => SaveDatabase.Open(_path);
        private static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private static string CheckName(string value, int min, int max)
        {
            value = (value ?? "").Trim().Normalize();
            if (value.Length < min || value.Length > max)
                throw new ArgumentException($"名称长度需要 {min} 至 {max} 个字符。");
            foreach (char c in value)
                if (!char.IsLetterOrDigit(c) && c != '_')
                    throw new ArgumentException("名称仅支持汉字、字母、数字和下划线。");
            return value;
        }

        private static Task<byte[]> Derive(string password, byte[] salt, int iterations)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 8 || password.Length > 128)
                throw new ArgumentException("密码长度需要 8 至 128 个字符。");
            if (iterations < 100000 || iterations > 2000000 || salt.Length != 16)
                throw new InvalidOperationException("账号记录异常。");
            return Task.Run(() =>
            {
                using var kdf = new Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256);
                return kdf.GetBytes(32);
            });
        }

        public async Task RegisterAsync(string username, string password)
        {
            string name = CheckName(username, 3, 24).ToLowerInvariant();
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            byte[] hash = await Derive(password, salt, Iterations);
            using var db = Open();
            db.Execute("INSERT INTO Account VALUES(?,?,?,?,?,?,NULL) ON CONFLICT(username) DO NOTHING",
                Guid.NewGuid().ToString("N"), name, Convert.ToBase64String(salt),
                Convert.ToBase64String(hash), Iterations, Now);
            db.Query("SELECT changes()", row =>
            {
                if (Number(row, 0) == 0) throw new ArgumentException("该账号已注册。");
            });
        }

        public async Task LoginAsync(string username, string password)
        {
            Logout();
            string name = CheckName(username, 3, 24).ToLowerInvariant();
            string id = null;
            byte[] salt = new byte[16], expected = new byte[32];
            int rounds = Iterations;
            using (var db = Open())
                db.Query("SELECT id,salt,passwordHash,iterations FROM Account WHERE username=?", row =>
                {
                    id = Text(row, 0);
                    salt = Convert.FromBase64String(Text(row, 1));
                    expected = Convert.FromBase64String(Text(row, 2));
                    rounds = checked((int)Number(row, 3));
                }, name);
            byte[] hash = await Derive(password, salt, rounds);
            if (!CryptographicOperations.FixedTimeEquals(hash, expected) || id == null)
                throw new ArgumentException("账号或密码错误。");
            using var connection = Open();
            connection.Execute("UPDATE Account SET lastLogin=? WHERE id=?", Now, id);
            _account = id;
            Username = name;
        }

        public void Logout()
        {
            Selected = null;
            Preferences.Clear();
            Journal.SwitchCharacter(null);
            _account = null;
            Username = null;
        }

        private string Account => _account ?? throw new InvalidOperationException("请先登录。");

        public List<CharacterSummary> Characters()
        {
            var list = new List<CharacterSummary>();
            using var db = Open();
            db.Query(@"SELECT c.id,c.name,c.saveKey,c.profession,coalesce(p.level,1)
                FROM Character c LEFT JOIN Player p ON p.id=c.saveKey
                WHERE c.account=? ORDER BY c.lastLogin DESC,c.created,c.rowid", row =>
                list.Add(new CharacterSummary(Text(row, 0), Text(row, 1), Text(row, 2),
                    Text(row, 3), (int)Number(row, 4))), Account);
            return list;
        }

        public void CreateCharacter(string name)
        {
            name = CheckName(name, 1, 12);
            using var db = Open();
            db.Execute("BEGIN IMMEDIATE");
            string id = Guid.NewGuid().ToString("N");
            db.Execute(@"INSERT INTO Character VALUES(?,?,?,?,?,?,NULL)
                ON CONFLICT(account,name) DO NOTHING", id, Account, name,
                "local_" + id, "冒险者", Now);
            db.Query("SELECT changes()", row =>
            {
                if (Number(row, 0) == 0) throw new ArgumentException("当前账号已有同名角色。");
            });
            db.Execute("COMMIT");
        }

        public void Select(string id)
        {
            Selected = null;
            Preferences.Clear();
            Journal.SwitchCharacter(null);
            var character = Characters().Find(c => c.Id == id);
            if (character == null) throw new ArgumentException("此角色不属于当前账号。");
            using var db = Open();
            db.Execute("UPDATE Character SET lastLogin=? WHERE id=? AND account=?", Now, id, Account);
            Selected = character;
            try
            {
                Preferences.Load(db, character.Id);
                Journal.SwitchCharacter(db, character.Id);
            }
            catch
            {
                Selected = null;
                Preferences.Clear();
                Journal.SwitchCharacter(null);
                throw;
            }
        }

        private void SaveDiscovery(int enemy, int stage, int viewed)
        {
            if (Selected == null) return;
            try
            {
                using var db = Open();
                db.Execute(@"INSERT INTO CharacterBestiary(owner,enemy,stage,viewed) VALUES(?,?,?,?)
                    ON CONFLICT(owner,enemy) DO UPDATE SET
                    stage=max(stage,excluded.stage),viewed=max(viewed,excluded.viewed)",
                    Selected.Id, enemy, stage, viewed);
            }
            catch (System.IO.IOException ex)
            {
                Game.Foundation.Log.Error($"[Bestiary] 保存图鉴失败。{ex.Message}");
            }
        }
    }
}
