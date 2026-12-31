using System.Collections.Generic;

namespace Xiyou
{
    public class Player
    {
        public int seat;
        public Identity id;
        public bool human;
        public string heroKey;
        public HeroData hero;
        public string hero2Key;
        public HeroData hero2;
        public int team;
        public int hp;
        public int maxHp;
        public List<Card> hand = new List<Card>();
        public List<Card> delays = new List<Card>();
        public Card weapon;
        public Card armor;
        public Card horseAtk;
        public Card horseDef;
        public bool dead;
        public bool revealed;

        public bool skipPlay;
        public bool skipDraw;
        public int killsThisTurn;
        public bool wineBonus;
        public bool wineUsed;
        public int killBonusTurn;
        public int drawBonusTurn;
        public bool unlimitedKill;
        public bool guardShield;
        public bool firstGuard;
        public bool limitUsed;
        public bool flipNext;
        public bool chained;
        public int noKillTurns;

        public string Name { get { return hero != null ? hero.name : "？"; } }
        public bool Alive { get { return !dead; } }
        public int EquipCount() { int n = 0; if (weapon != null) n++; if (armor != null) n++; if (horseAtk != null) n++; if (horseDef != null) n++; return n; }
    }

    public class Game
    {
        public List<Player> players = new List<Player>();
        public List<Card> deck = new List<Card>();
        public List<Card> discard = new List<Card>();
        public List<string> log = new List<string>();
        public int turn;
        public int round;
        public Phase phase = Phase.None;
        public bool over;
        public string winner = "";
        public Player me;
        public int total = 5;
        public GameMode mode = GameMode.Identity;

        public void AddLog(string s)
        {
            log.Add(s);
            if (log.Count > 200) log.RemoveAt(0);
        }

        public int AliveCount()
        {
            int n = 0;
            for (int i = 0; i < players.Count; i++) if (players[i].Alive) n++;
            return n;
        }

        public List<Player> AliveList()
        {
            List<Player> list = new List<Player>();
            for (int i = 0; i < players.Count; i++) if (players[i].Alive) list.Add(players[i]);
            return list;
        }
    }
}
