using System.Collections.Generic;
using UnityEngine;

namespace Xiyou
{
    public static class Skills
    {
        public static bool HasSkill(Player p, string key)
        {
            if (p == null) return false;
            if (p.hero != null && p.hero.skills != null)
                for (int i = 0; i < p.hero.skills.Length; i++)
                    if (p.hero.skills[i].key == key) return true;
            if (p.hero2 != null && p.hero2.skills != null)
                for (int i = 0; i < p.hero2.skills.Length; i++)
                    if (p.hero2.skills[i].key == key) return true;
            return false;
        }

        public static int DistanceIn(Player p)
        {
            int n = 0;
            if (HasSkill(p, "xiaotian") || HasSkill(p, "bianhua") || HasSkill(p, "yuncheng")) n++;
            if (p.horseAtk != null) n++;
            return n;
        }

        public static int DistanceOut(Player p)
        {
            int n = 0;
            if (HasSkill(p, "qiancheng") || HasSkill(p, "longlin")) n++;
            if (p.horseDef != null) n++;
            return n;
        }

        public static int RangeBonus(Player p)
        {
            return HasSkill(p, "ruyi") ? 1 : 0;
        }

        public static int HandLimitBonus(Player p)
        {
            int n = 0;
            if (HasSkill(p, "tanlan")) n += 2;
            if (HasSkill(p, "dadu")) n += 2;
            if (HasSkill(p, "yalong")) n += 1;
            if (HasSkill(p, "tongbing")) n += p.EquipCount();
            return n;
        }

        public static int ExtraDraw(Player p)
        {
            int n = 0;
            if (HasSkill(p, "changong")) n++;
            if (HasSkill(p, "dixian")) n++;
            if (HasSkill(p, "shuixing")) n++;
            return n;
        }

        public static int HealBonus(Player p)
        {
            if (HasSkill(p, "jingping") || HasSkill(p, "xiandan")) return 1;
            return 0;
        }

        public static bool KillUnblockable(Player src, Card card, Player tgt)
        {
            if (HasSkill(src, "huoyan")) return true;
            if (HasSkill(src, "huohai") && card != null && card.IsRed) return true;
            if (HasSkill(src, "fengsha") && card != null && card.IsBlack) return true;
            if (HasSkill(src, "niujin") && tgt != null && tgt.hand.Count <= src.hand.Count) return true;
            return false;
        }

        public static int KillDamageBonus(Player src, Card card, Player tgt)
        {
            int n = 0;
            if (HasSkill(src, "moshen")) n++;
            if (HasSkill(src, "liaoya") && tgt != null && tgt.hand.Count <= src.hand.Count) n++;
            if (src.weapon != null && src.weapon.name == "宣花斧" && tgt != null && tgt.hand.Count == 0) n++;
            if (card != null && card.element == "fire" && tgt != null && tgt.armor != null && tgt.armor.name == "藤萝软甲") n++;
            return n;
        }

        public static int ModifyDamage(Player tgt, int amount, Player src, Card card)
        {
            if (amount <= 0) return amount;

            if (tgt.armor != null)
            {
                if (tgt.armor.name == "锁子黄金甲" && card != null && card.IsBlack) return 0;
                if (tgt.armor.name == "藤萝软甲" && card != null && card.IsKill && !card.HasElement) return 0;
                if (tgt.armor.name == "青毛狮甲" && amount > 1) amount = 1;
            }
            if (card != null && card.element == "fire" && tgt.armor != null && tgt.armor.name == "藤萝软甲") amount++;

            if (HasSkill(tgt, "taota") || HasSkill(tgt, "yishan") || HasSkill(tgt, "jingang")) amount--;
            if (HasSkill(tgt, "gangjia") && card != null && card.IsKill) amount--;
            if (HasSkill(tgt, "houshi") && card != null && card.IsKill) amount--;
            if (HasSkill(tgt, "zhonghou") && src != null && src.hand.Count > tgt.hand.Count) amount--;
            if (HasSkill(tgt, "fujin") && src != null && src.hand.Count > tgt.hand.Count) amount--;
            if (HasSkill(tgt, "sanbian") && !tgt.firstGuard) { tgt.firstGuard = true; return 0; }

            if (amount < 0) amount = 0;
            return amount;
        }

        public static void OnDamaged(Game g, Player tgt, Player src, int amount)
        {
            int i;
            if (HasSkill(tgt, "qujing") || HasSkill(tgt, "lunhui"))
            {
                for (i = 0; i < amount; i++) DrawTo(g, tgt, 1);
                g.AddLog(tgt.Name + " 受伤摸牌。");
            }
            if (HasSkill(tgt, "yaohuo") || HasSkill(tgt, "duci"))
            {
                if (src != null && src.Alive)
                {
                    src.hp -= 1;
                    g.AddLog(tgt.Name + " 反伤 " + src.Name + " 1 点。");
                    if (src.hp <= 0) { src.hp = 0; src.dead = true; src.revealed = true; g.AddLog("💀 " + src.Name + " 阵亡。"); }
                }
            }
            if (HasSkill(tgt, "pansi") || HasSkill(tgt, "naobo"))
            {
                if (src != null && src.hand.Count > 0)
                {
                    Card d = src.hand[Random.Range(0, src.hand.Count)];
                    src.hand.Remove(d);
                    g.discard.Add(d);
                    g.AddLog(src.Name + " 被弃置一张手牌。");
                }
            }
        }

        public static void OnKillHit(Game g, Player src, Player tgt, Card card)
        {
            if (HasSkill(src, "jiuchi") || HasSkill(src, "qinlong")) DrawTo(g, src, 1);
            if (HasSkill(src, "jiangyao") || HasSkill(src, "dinghai"))
            {
                if (tgt.hand.Count > 0)
                {
                    Card d = tgt.hand[Random.Range(0, tgt.hand.Count)];
                    tgt.hand.Remove(d);
                    g.discard.Add(d);
                    g.AddLog(src.Name + " 弃置 " + tgt.Name + " 一张牌。");
                }
            }
        }

        static void DrawTo(Game g, Player p, int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (g.deck.Count == 0) return;
                p.hand.Add(g.deck[0]);
                g.deck.RemoveAt(0);
            }
        }

        public static Card FindByName(Player p, string name)
        {
            for (int i = 0; i < p.hand.Count; i++) if (p.hand[i].name == name) return p.hand[i];
            return null;
        }

        public static Card FindKill(Player p)
        {
            for (int i = 0; i < p.hand.Count; i++) if (p.hand[i].IsKill) return p.hand[i];
            return null;
        }

        public static Card FindDodge(Player p, Card kill)
        {
            for (int i = 0; i < p.hand.Count; i++) if (p.hand[i].type == CardType.Dodge) return p.hand[i];
            if (HasSkill(p, "kuangfeng"))
            {
                for (int i = 0; i < p.hand.Count; i++) if (p.hand[i].IsBlack) return p.hand[i];
            }
            return null;
        }

        public static Card FindHeal(Player p)
        {
            Card c = FindByName(p, "回春丹");
            if (c != null) return c;
            return FindByName(p, "酒");
        }

        public static Card FindUsableTrick(Player p)
        {
            string[] order = new string[] { "身外身法", "甘露回春", "群妖围攻", "天罗地网", "大圣偷桃", "打翻丹炉" };
            for (int k = 0; k < order.Length; k++)
            {
                for (int i = 0; i < p.hand.Count; i++)
                    if (p.hand[i].name == order[k]) return p.hand[i];
            }
            return null;
        }

        public static string ActiveEffect(string key)
        {
            if (key == "tianlei" || key == "zhanchi" || key == "suoming" || key == "sanwei") return "dmg1";
            if (key == "liandan" || key == "budai") return "draw2";
            if (key == "renshen" || key == "cihang" || key == "yangliu") return "heal1";
            if (key == "huapi" || key == "zhaoan") return "steal1";
            if (key == "hulu") return "discard1";
            if (key == "jindu" || key == "huangjin" || key == "zhuwang") return "bind";
            if (key == "taoyan" || key == "xingyu") return "drawall";
            if (key == "yuegong") return "drawself2";
            if (key == "bajiao") return "discard2";
            if (key == "wuzhang") return "flip";
            if (key == "fenguo" || key == "fenghuo") return "unlimited";
            if (key == "pudu") return "healall";
            if (key == "huiyan" || key == "lingyin") return "peek";
            if (key == "toubao") return "stealequip";
            if (key == "huangfeng") return "demandkill";
            if (key == "pantao") return "heal1";
            if (key == "yaoshu" || key == "qishier") return "askill";
            if (key == "qiansi") return "bind";
            return "";
        }
    }
}
