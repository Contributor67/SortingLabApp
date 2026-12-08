using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using SortingLabApp.Models;

namespace SortingLabApp.Algorithms.Strings
{
    public static class TextGenerator
    {
        private static readonly string[] CommonWords = new[]
        {
            "the", "be", "to", "of", "and", "a", "in", "that", "have", "i",
            "it", "for", "not", "on", "with", "he", "as", "you", "do", "at",
            "this", "but", "his", "by", "from", "they", "we", "say", "her", "she",
            "or", "an", "will", "my", "one", "all", "would", "there", "their", "what",
            "so", "up", "out", "if", "about", "who", "get", "which", "go", "me",
            "when", "make", "can", "like", "time", "no", "just", "him", "know", "take",
            "people", "into", "year", "your", "good", "some", "could", "them", "see", "other",
            "than", "then", "now", "look", "only", "come", "its", "over", "think", "also",
            "back", "after", "use", "two", "how", "our", "work", "first", "well", "way",
            "even", "new", "want", "because", "any", "these", "give", "day", "most", "us"
        };

        private static readonly string[] BaseVerbs = new[]
        {
            "compute", "sort", "merge", "search", "build", "create", "design", "develop", "process", "analyze",
            "check", "verify", "test", "measure", "compare", "count", "store", "load", "save", "read",
            "write", "print", "render", "draw", "animate", "move", "shift", "swap", "split", "join",
            "pack", "parse", "format", "filter", "select", "update", "delete", "insert", "remove", "replace",
            "scan", "track", "trace", "log", "report", "record", "play", "pause", "stop", "start",
            "reset", "clear", "clean", "open", "close", "connect", "link", "bind", "map", "reduce",
            "fold", "hash", "index", "query", "fetch", "push", "pop", "peek", "queue", "stack",
            "allocate", "free", "collect", "compile", "execute", "run", "call", "return", "throw", "catch",
            "handle", "guard", "lock", "unlock", "wait", "notify", "signal", "stream", "buffer", "cache",
            "compress", "encode", "decode", "encrypt", "decrypt", "sign", "hashify", "validate", "balance", "rotate",
            "scale", "shrink", "grow", "expand", "adapt", "adjust", "align", "arrange", "order", "rank",
            "group", "cluster", "partition", "divide", "conquer", "solve", "prove", "learn", "teach", "explain",
            "describe", "define", "declare", "export", "import", "publish", "install", "upgrade", "deploy", "monitor"
        };

        private static readonly string[] BaseAdjectives = new[]
        {
            "fast", "quick", "slow", "short", "long", "high", "low", "big", "small", "large",
            "tiny", "huge", "wide", "narrow", "deep", "shallow", "clean", "clear", "bright", "dark",
            "light", "heavy", "hard", "soft", "strong", "weak", "sharp", "smooth", "rough", "flat",
            "round", "square", "linear", "cubic", "simple", "complex", "easy", "smart", "clever", "wise",
            "exact", "strict", "fair", "true", "false", "valid", "empty", "full", "rich", "pure",
            "rare", "common", "usual", "normal", "real", "virtual", "local", "global", "public", "private",
            "static", "dynamic", "active", "passive", "stable", "random", "sorted", "ordered", "direct", "natural",
            "secure", "safe", "open", "closed", "ready", "busy", "free", "fresh", "modern", "classic",
            "ancient", "young", "old", "early", "late", "final", "initial", "primary", "major", "minor",
            "central", "inner", "outer", "upper", "lower", "left", "right", "front", "back", "whole"
        };

        private static readonly string[] BaseNouns = new[]
        {
            "algorithm", "array", "list", "tree", "graph", "node", "edge", "path", "root", "leaf",
            "branch", "stack", "queue", "heap", "table", "hash", "bucket", "index", "key", "value",
            "pair", "record", "field", "column", "row", "file", "folder", "disk", "memory", "cache",
            "buffer", "stream", "byte", "bit", "word", "string", "char", "letter", "number", "digit",
            "counter", "timer", "clock", "step", "pass", "phase", "cycle", "loop", "block", "chunk",
            "frame", "window", "panel", "button", "slider", "chart", "screen", "pixel", "color", "theme",
            "font", "style", "layout", "grid", "canvas", "card", "badge", "label", "title", "header",
            "footer", "menu", "tool", "task", "job", "thread", "process", "core", "server", "client",
            "network", "packet", "port", "socket", "router", "host", "domain", "route", "model", "view",
            "service", "helper", "engine", "parser", "lexer", "writer", "reader", "driver", "kernel", "system",
            "program", "module", "class", "struct", "method", "object", "event", "state", "action", "result",
            "error", "limit", "range", "bound", "scale", "ratio", "score", "level", "depth", "width",
            "height", "length", "size", "weight", "speed", "power", "energy", "force", "space", "place",
            "world", "earth", "ocean", "river", "mountain", "forest", "desert", "island", "city", "town",
            "country", "nation", "region", "border", "capital", "house", "room", "door", "wall", "floor"
        };

        private static readonly string[] ExtendedDictionary = BuildExtendedDictionary();

        private static string[] BuildExtendedDictionary()
        {
            var words = new HashSet<string>(StringComparer.Ordinal);

            foreach (var w in CommonWords) words.Add(w);

            string[] verbPrefixes = { "", "re", "pre", "un", "de", "over", "under", "auto", "mis", "out" };
            foreach (var v in BaseVerbs)
            {
                foreach (var p in verbPrefixes)
                {
                    string stem = p + v;
                    words.Add(stem);
                    words.Add(stem + "s");
                    if (stem.EndsWith("e"))
                    {
                        words.Add(stem + "d");
                        words.Add(stem[..^1] + "ing");
                        words.Add(stem + "r");
                    }
                    else
                    {
                        words.Add(stem + "ed");
                        words.Add(stem + "ing");
                        words.Add(stem + "er");
                    }
                }
            }

            string[] adjPrefixes = { "", "un", "non", "super", "hyper", "ultra", "semi", "sub" };
            foreach (var a in BaseAdjectives)
            {
                foreach (var p in adjPrefixes)
                {
                    string adj = p + a;
                    words.Add(adj);
                    words.Add(adj + "ly");
                    words.Add(adj + "ness");
                    if (p == "")
                    {
                        if (adj.EndsWith("e"))
                        {
                            words.Add(adj + "r");
                            words.Add(adj + "st");
                        }
                        else if (!adj.EndsWith("y"))
                        {
                            words.Add(adj + "er");
                            words.Add(adj + "est");
                        }
                    }
                }
            }

            string[] nounPrefixes = { "", "sub", "multi", "micro", "macro", "meta", "auto", "inter", "mini", "mega" };
            foreach (var n in BaseNouns)
            {
                foreach (var p in nounPrefixes)
                {
                    string noun = p + n;
                    words.Add(noun);
                    words.Add(noun.EndsWith("s") || noun.EndsWith("x") || noun.EndsWith("ch") || noun.EndsWith("sh")
                        ? noun + "es"
                        : noun + "s");
                }
            }

            return new List<string>(words).ToArray();
        }

        public static int DictionarySize => ExtendedDictionary.Length;

        public static string GenerateText(int wordCount)
        {
            var rng = new Random();
            var words = new List<string>(wordCount);

            for (int i = 0; i < wordCount; i++)
            {
                // 45% выбор из частых слов (эффект закона Ципфа), 55% из расширенного словаря (тысячи уникальных слов)
                if (rng.NextDouble() < 0.45)
                {
                    words.Add(CommonWords[rng.Next(CommonWords.Length)]);
                }
                else
                {
                    words.Add(ExtendedDictionary[rng.Next(ExtendedDictionary.Length)]);
                }
            }

            return string.Join(" ", words);
        }

        public static string[] Tokenize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();

            // Извлекаем только слова, состоящие из букв, и переводим в нижний регистр
            var matches = Regex.Matches(text.ToLowerInvariant(), @"\b[a-zA-Zа-яА-ЯёЁ]+\b");
            var result = new string[matches.Count];
            for (int i = 0; i < matches.Count; i++)
            {
                result[i] = matches[i].Value;
            }
            return result;
        }

        public static List<WordFrequency> CountFrequenciesFromSorted(string[] sortedWords)
        {
            var list = new List<WordFrequency>();
            if (sortedWords == null || sortedWords.Length == 0) return list;

            int total = sortedWords.Length;
            int currentCount = 1;
            string currentWord = sortedWords[0];

            for (int i = 1; i < total; i++)
            {
                if (sortedWords[i] == currentWord)
                {
                    currentCount++;
                }
                else
                {
                    list.Add(new WordFrequency
                    {
                        Word = currentWord,
                        Count = currentCount,
                        FrequencyPercent = (double)currentCount / total * 100.0
                    });

                    currentWord = sortedWords[i];
                    currentCount = 1;
                }
            }

            // Добавляем последнее слово
            list.Add(new WordFrequency
            {
                Word = currentWord,
                Count = currentCount,
                FrequencyPercent = (double)currentCount / total * 100.0
            });

            // Сортируем список частот по убыванию количества
            list.Sort((a, b) => b.Count != a.Count ? b.Count.CompareTo(a.Count) : string.CompareOrdinal(a.Word, b.Word));

            // Проставляем ранги
            for (int i = 0; i < list.Count; i++)
            {
                list[i].Rank = i + 1;
            }

            return list;
        }
    }
}
