using System;
using System.Collections.Generic;
using UnityEngine;

namespace GillaUnleashed
{
    public class QuestDef
    {
        public string Id, Text;
        public float Goal;
        public int Reward, MinLevel;
        public QuestDef(string id, string text, float goal, int reward, int minLevel = 1)
        { Id = id; Text = text; Goal = goal; Reward = reward; MinLevel = minLevel; }
        public string Label => string.Format(Text, Goal);
    }

    /// <summary>3 daily quests, picked fresh each day. Claim them at the quest board in the lobby.</summary>
    public static class Quests
    {
        public const int PerDay = 3;
        public static event Action Changed;

        static readonly QuestDef[] Pool =
        {
            new QuestDef("loot",     "Grab {0} loot in the Monster Area", 15, 300),
            new QuestDef("survive",  "Survive {0} seconds while hunted", 90, 350),
            new QuestDef("summon",   "Summon {0} monsters", 3, 150),
            new QuestDef("escape",   "Escape the Monster Area alive {0} times", 2, 300),
            new QuestDef("launch",   "Do {0} big arm launches", 20, 200),
            new QuestDef("platform", "Make {0} platforms", 10, 150),
            new QuestDef("bundle",   "Claim or wear {0} bundle", 1, 100),
            new QuestDef("tp",       "Use the TP Gun {0} times", 5, 200, 5),
            new QuestDef("fly",      "Fly for {0} seconds", 30, 200, 5),
            new QuestDef("boss",     "Defeat Error 404 {0} time", 1, 600, 20),
            new QuestDef("tool",     "Use Tool Menu tools {0} times", 10, 250, 14),
            new QuestDef("core",     "Slap {0} Error 404 cores", 5, 300, 20),
        };

        static string Today => DateTime.Now.ToString("yyyyMMdd");

        static void EnsureToday()
        {
            if (PlayerPrefs.GetString("gu_q_day", "") == Today) return;

            var rng = new System.Random(int.Parse(Today));
            var options = new List<QuestDef>();
            foreach (var q in Pool) if (Progress.Level >= q.MinLevel) options.Add(q);
            var ids = new List<string>();
            while (ids.Count < PerDay && options.Count > 0)
            {
                int i = rng.Next(options.Count);
                ids.Add(options[i].Id);
                options.RemoveAt(i);
            }
            PlayerPrefs.SetString("gu_q_day", Today);
            PlayerPrefs.SetString("gu_q_ids", string.Join(",", ids));
            foreach (var q in Pool)
            {
                PlayerPrefs.SetFloat("gu_q_p_" + q.Id, 0);
                PlayerPrefs.SetInt("gu_q_c_" + q.Id, 0);
            }
            PlayerPrefs.Save();
        }

        public static List<QuestDef> TodayList()
        {
            EnsureToday();
            var list = new List<QuestDef>();
            foreach (var id in PlayerPrefs.GetString("gu_q_ids", "").Split(','))
                foreach (var q in Pool) if (q.Id == id) list.Add(q);
            return list;
        }

        public static float ProgressOf(QuestDef q) => Mathf.Min(PlayerPrefs.GetFloat("gu_q_p_" + q.Id, 0), q.Goal);
        public static bool Done(QuestDef q) => ProgressOf(q) >= q.Goal;
        public static bool Claimed(QuestDef q) => PlayerPrefs.GetInt("gu_q_c_" + q.Id, 0) == 1;

        /// <summary>Call from gameplay, e.g. Quests.Report("loot", 1).</summary>
        public static void Report(string id, float amount)
        {
            foreach (var q in TodayList())
            {
                if (q.Id != id || Claimed(q) || Done(q)) continue;
                float before = PlayerPrefs.GetFloat("gu_q_p_" + id, 0);
                float after = before + amount;
                PlayerPrefs.SetFloat("gu_q_p_" + id, after);
                if (after >= q.Goal) Hud.Toast($"QUEST DONE: {q.Label} — claim it at the quest board");
                if (Mathf.FloorToInt(after) != Mathf.FloorToInt(before)) Changed?.Invoke();
            }
        }

        public static void Claim(QuestDef q)
        {
            if (Claimed(q)) { Hud.Toast("Already claimed"); return; }
            if (!Done(q)) { Hud.Toast($"Not done yet: {Mathf.FloorToInt(ProgressOf(q))}/{q.Goal}"); return; }
            PlayerPrefs.SetInt("gu_q_c_" + q.Id, 1);
            PlayerPrefs.Save();
            Hud.Toast($"+{q.Reward} XP  +10 Mod Shards — quest claimed!");
            Progress.AddXP(q.Reward);
            Progress.AddShards(10, true);
            Changed?.Invoke();
        }
    }
}
