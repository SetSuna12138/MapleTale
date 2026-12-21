namespace Game.Core
{
    public static class RedDotKeys
    {
        public const string Root = "Root";
        public const string Achievements = Root + "/Achievements";
        public const string Book = Root + "/Bestiary";
        public const string Monsters = Book + "/Small";
        public const string Bosses = Book + "/Boss";
        public const string Bag = Root + "/Bag";
        public const string Tasks = Root + "/Quest";
        public const string Character = Root + "/Character";
        public const string Level = Character + "/Level";
        public static string Species(int id, bool boss) => (boss ? Bosses : Monsters) + "/" + id;
        public static string Category(int type) => type == 0 ? Bag : Bag + "/" + type;
        public static string Item(int type, int item, int instance) =>
            Category(type) + "/" + item + (instance == 0 ? "" : "-" + instance);
        public static string Quest(int id) => Tasks + "/" + id;
    }
}
