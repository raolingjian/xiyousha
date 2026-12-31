using System;

namespace Xiyou
{
    public enum Camp { Jun, Chen, Min, Yao }
    public enum Suit { Spade, Heart, Club, Diamond }
    public enum CardType { Kill, Dodge, Heal, Trick, Delay, Equip }
    public enum Phase { None, Start, Judge, Draw, Play, Discard, End }
    public enum Identity { Lord, Loyal, Rebel, Spy }
    public enum Pending { None, Play, Target, Dodge, Dying, Discard, Jinchan }
    public enum GameMode { Identity, Dual, Team3v3, Dungeon }

    [Serializable]
    public class SkillData
    {
        public string key;
        public string name;
        public string type;
        public string cost;
        public bool target;
        public string desc;
    }

    [Serializable]
    public class HeroData
    {
        public string key;
        public string name;
        public string camp;
        public int hp;
        public SkillData[] skills;
        public string limitName;
        public string limitTpl;
        public int limitN;
        public string limitElement;
        public string limitDesc;
        public string prepName;
        public string prepTpl;
        public string prepDesc;
    }

    [Serializable]
    public class HeroTable
    {
        public HeroData[] heroes;
    }

    [Serializable]
    public class CardDef
    {
        public string name;
        public string type;
        public string desc;
        public string sub;
        public int range;
        public bool killUnlimited;
        public bool ignoreArmor;
        public bool forceHit;
        public bool wine;
        public string element;
    }

    [Serializable]
    public class DeckGroup
    {
        public string name;
        public string suit;
        public int from;
        public int count;
        public int step;
    }

    [Serializable]
    public class CardTable
    {
        public CardDef[] cards;
        public DeckGroup[] deck;
    }

    public class Card
    {
        public int id;
        public string name;
        public CardType type;
        public Suit suit;
        public int value;
        public string desc;
        public string sub;
        public int range;
        public bool killUnlimited;
        public bool ignoreArmor;
        public bool forceHit;
        public bool wine;
        public string element;

        public bool IsRed { get { return suit == Suit.Heart || suit == Suit.Diamond; } }
        public bool IsBlack { get { return suit == Suit.Spade || suit == Suit.Club; } }
        public bool IsKill { get { return type == CardType.Kill; } }

        public string SuitSym
        {
            get
            {
                if (suit == Suit.Spade) return "♠";
                if (suit == Suit.Heart) return "♥";
                if (suit == Suit.Club) return "♣";
                return "♦";
            }
        }

        public string ValueName
        {
            get
            {
                if (value == 1) return "A";
                if (value == 11) return "J";
                if (value == 12) return "Q";
                if (value == 13) return "K";
                return value.ToString();
            }
        }

        public string Label { get { return SuitSym + ValueName; } }
        public bool HasElement { get { return element == "fire" || element == "thunder"; } }
    }
}
