using System.Collections.Generic;
using UnityEngine;

namespace Xiyou
{
    public static class Catalog
    {
        public static readonly Dictionary<string, HeroData> Heroes = new Dictionary<string, HeroData>();
        static readonly Dictionary<string, CardDef> Defs = new Dictionary<string, CardDef>();
        static readonly List<DeckGroup> Groups = new List<DeckGroup>();
        static readonly List<string> Order = new List<string>();
        static int _cardId = 1;
        public static bool Loaded;

        public static void Load()
        {
            if (Loaded) return;
            Loaded = true;
            TextAsset h = Resources.Load<TextAsset>("Xiyou/heroes");
            TextAsset c = Resources.Load<TextAsset>("Xiyou/cards");
            if (h == null || c == null)
            {
                Debug.LogError("[Xiyou] 缺配表：Assets/Xiyou/Resources/Xiyou/heroes.json、cards.json");
                return;
            }
            HeroTable ht = JsonUtility.FromJson<HeroTable>(h.text);
            if (ht != null && ht.heroes != null)
            {
                for (int i = 0; i < ht.heroes.Length; i++)
                {
                    Heroes[ht.heroes[i].key] = ht.heroes[i];
                    Order.Add(ht.heroes[i].key);
                }
            }
            CardTable ct = JsonUtility.FromJson<CardTable>(c.text);
            if (ct != null)
            {
                if (ct.cards != null)
                {
                    for (int i = 0; i < ct.cards.Length; i++) Defs[ct.cards[i].name] = ct.cards[i];
                }
                if (ct.deck != null) Groups.AddRange(ct.deck);
            }
            Debug.Log("[Xiyou] 配表载入：武将 " + Heroes.Count + "，牌组 " + Groups.Count);
        }

        public static HeroData Hero(string key)
        {
            HeroData d;
            if (key != null && Heroes.TryGetValue(key, out d)) return d;
            return null;
        }

        public static List<string> IdentityPool()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Order.Count; i++)
            {
                HeroData h = Heroes[Order[i]];
                if (h.camp != "yao") list.Add(h.key);
            }
            return list;
        }

        public static List<string> MonsterPool()
        {
            List<string> list = new List<string>();
            for (int i = 0; i < Order.Count; i++)
            {
                HeroData h = Heroes[Order[i]];
                if (h.camp == "yao") list.Add(h.key);
            }
            return list;
        }

        public static List<Card> BuildDeck()
        {
            List<Card> deck = new List<Card>();
            for (int g = 0; g < Groups.Count; g++)
            {
                DeckGroup grp = Groups[g];
                CardDef def;
                if (!Defs.TryGetValue(grp.name, out def)) continue;
                for (int n = 0; n < grp.count; n++)
                {
                    Card card = new Card();
                    card.id = _cardId++;
                    card.name = def.name;
                    card.desc = def.desc;
                    card.sub = def.sub;
                    card.range = def.range;
                    card.killUnlimited = def.killUnlimited;
                    card.ignoreArmor = def.ignoreArmor;
                    card.forceHit = def.forceHit;
                    card.wine = def.wine;
                    card.element = def.element;
                    card.type = ParseType(def.type);
                    card.suit = ParseSuit(grp.suit);
                    card.value = grp.step == 0 ? grp.from : grp.from + n;
                    deck.Add(card);
                }
            }
            return deck;
        }

        static CardType ParseType(string s)
        {
            if (s == "kill") return CardType.Kill;
            if (s == "dodge") return CardType.Dodge;
            if (s == "heal") return CardType.Heal;
            if (s == "delay") return CardType.Delay;
            if (s == "equip") return CardType.Equip;
            return CardType.Trick;
        }

        static Suit ParseSuit(string s)
        {
            if (s == "heart") return Suit.Heart;
            if (s == "club") return Suit.Club;
            if (s == "diamond") return Suit.Diamond;
            return Suit.Spade;
        }
    }
}
