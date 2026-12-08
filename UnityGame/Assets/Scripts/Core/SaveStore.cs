using System;
using System.IO;

namespace ZooRummel
{
    public static class SaveStore
    {
        public static GameState Load(string path, Func<string, GameState> deserialize, Action<GameState> validate)
        {
            Exception failure = null;
            foreach (var candidate in new[] { path, path + ".backup" })
            {
                if (!File.Exists(candidate)) continue;
                try
                {
                    var state = deserialize(File.ReadAllText(candidate));
                    if (state == null) throw new InvalidDataException("Leerer Spielstand.");
                    validate(state);
                    return state;
                }
                catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is InvalidDataException)
                {
                    failure = ex;
                }
            }
            if (failure != null) throw new InvalidDataException("Spielstand und Sicherung konnten nicht geladen werden.", failure);
            return null;
        }

        public static void Save(string path, GameState state, Func<GameState, string> serialize)
            => SaveText(path, serialize(state));

        public static void SaveText(string path, string json)
        {
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, json);
            if (File.Exists(path)) File.Replace(temporary, path, path + ".backup");
            else File.Move(temporary, path);
        }
    }
}
