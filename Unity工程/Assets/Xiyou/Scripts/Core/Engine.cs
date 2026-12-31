using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Xiyou
{
    public class Engine
    {
        public Game G = new Game();
        public Pending Pending = Pending.None;
        public bool WaitHuman;
        public List<int> ValidTargets = new List<int>();
        public string Hint = "";
        public Card ActCard;
        public Player ActTarget;
        public bool ActEnd;
        public string ActSkill;

        bool _dodged;
        bool _rescued;
        bool _jinchan;
        readonly List<Card> _discards = new List<Card>();
        readonly Stack<IEnumerator> _stack = new Stack<IEnumerator>();

        public struct FxItem { public int seat; public string text; public int kind; }
        public readonly List<FxItem> Fx = new List<FxItem>();

        public void AddFx(int seat, string text, int kind)
        {
            FxItem it = new FxItem();
            it.seat = seat; it.text = text; it.kind = kind;
            Fx.Add(it);
        }

        public void Tick()
        {
            if (WaitHuman) return;
            while (_stack.Count > 0)
            {
                IEnumerator top = _stack.Peek();
                if (!top.MoveNext()) { _stack.Pop(); continue; }
                object cur = top.Current;
                if (cur is IEnumerator) { _stack.Push((IEnumerator)cur); continue; }
                return;
            }
        }

        public void Begin(string humanHero, GameMode mode, string humanHero2)
        {
            Catalog.Load();
            G.mode = mode;

            if (mode == GameMode.Team3v3 || mode == GameMode.Dungeon) BuildTeam(mode, humanHero, humanHero2);
            else BuildIdentity(mode, humanHero, humanHero2);

            G.deck = Catalog.BuildDeck();
            for (int i = G.deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Card t = G.deck[i]; G.deck[i] = G.deck[j]; G.deck[j] = t;
            }
            for (int i = 0; i < G.players.Count; i++) Draw(G.players[i], 4);

            G.turn = 0;
            G.round = 1;
            G.AddLog(ModeName(mode) + " 开始。你的武将：" + G.me.Name + (G.me.hero2 != null ? " + " + G.me.hero2.name : ""));
            _stack.Clear();
            _stack.Push(Run());
        }

        public static string ModeName(GameMode m)
        {
            if (m == GameMode.Dual) return "双将对决 5 人";
            if (m == GameMode.Team3v3) return "3v3 对抗";
            if (m == GameMode.Dungeon) return "降妖副本";
            return "身份场 5 人";
        }

        void BuildIdentity(GameMode mode, string humanHero, string humanHero2)
        {
            List<string> pool = Catalog.IdentityPool();
            Identity[] ids = new Identity[] { Identity.Lord, Identity.Loyal, Identity.Rebel, Identity.Rebel, Identity.Spy };
            for (int i = ids.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                Identity t = ids[i]; ids[i] = ids[j]; ids[j] = t;
            }

            List<string> used = new List<string>();
            for (int i = 0; i < 5; i++)
            {
                Player p = new Player();
                p.seat = i;
                p.id = ids[i];
                p.team = 0;
                p.human = (i == 0);
                p.revealed = (p.id == Identity.Lord);

                string hk;
                if (p.human) hk = humanHero;
                else
                {
                    hk = pool[Random.Range(0, pool.Count)];
                    int guard = 0;
                    while (used.Contains(hk) && guard < 200) { hk = pool[Random.Range(0, pool.Count)]; guard++; }
                }
                used.Add(hk);
                AssignHero(p, hk);

                if (mode == GameMode.Dual)
                {
                    if (p.human && !string.IsNullOrEmpty(humanHero2)) { p.hero2Key = humanHero2; p.hero2 = Catalog.Hero(humanHero2); used.Add(humanHero2); }
                    else
                    {
                        string hk2 = pool[Random.Range(0, pool.Count)];
                        int g2 = 0;
                        while ((used.Contains(hk2) || hk2 == p.heroKey) && g2 < 200) { hk2 = pool[Random.Range(0, pool.Count)]; g2++; }
                        used.Add(hk2);
                        p.hero2Key = hk2;
                        p.hero2 = Catalog.Hero(hk2);
                    }
                }

                int baseHp = p.hero != null ? p.hero.hp : 4;
                p.maxHp = baseHp + (p.id == Identity.Lord ? 1 : 0);
                p.hp = p.maxHp;
                G.players.Add(p);
            }
            G.total = 5;
            G.me = G.players[0];
        }

        void BuildTeam(GameMode mode, string humanHero, string humanHero2)
        {
            List<string> allyPool = Catalog.IdentityPool();
            List<string> monsterPool = Catalog.MonsterPool();
            List<string> used = new List<string>();

            for (int i = 0; i < 6; i++)
            {
                Player p = new Player();
                p.seat = i;
                p.human = (i == 0);
                p.team = i < 3 ? 0 : 1;
                p.id = p.team == 0 ? Identity.Loyal : Identity.Rebel;
                p.revealed = true;

                bool monster = (mode == GameMode.Dungeon && p.team == 1);
                string hk;
                if (p.human) hk = humanHero;
                else
                {
                    List<string> src = monster ? monsterPool : allyPool;
                    hk = src[Random.Range(0, src.Count)];
                    int guard = 0;
                    while (used.Contains(hk) && guard < 300) { hk = src[Random.Range(0, src.Count)]; guard++; }
                }
                used.Add(hk);
                AssignHero(p, hk);

                int baseHp = p.hero != null ? p.hero.hp : 4;
                if (monster) baseHp += 2;
                p.maxHp = baseHp;
                p.hp = p.maxHp;
                G.players.Add(p);
            }
            G.total = 6;
            G.me = G.players[0];
        }

        void AssignHero(Player p, string key)
        {
            p.heroKey = key;
            p.hero = Catalog.Hero(key);
        }

        public static string IdName(Identity id)
        {
            if (id == Identity.Lord) return "主公";
            if (id == Identity.Loyal) return "忠臣";
            if (id == Identity.Rebel) return "反贼";
            return "内奸";
        }

        IEnumerator Run()
        {
            yield return null;
            while (!G.over)
            {
                Player p = G.players[G.turn];
                if (p.dead) { AdvanceTurn(); yield return null; continue; }
                if (p.flipNext)
                {
                    p.flipNext = false;
                    G.AddLog(p.Name + " 翻面，跳过本回合。");
                    AdvanceTurn(); yield return null; continue;
                }

                ResetTurn(p);
                G.phase = Phase.Start;
                yield return StartPhase(p);
                if (G.over) yield break;

                G.phase = Phase.Judge;
                yield return JudgePhase(p);
                if (G.over) yield break;

                G.phase = Phase.Draw;
                yield return DrawPhase(p);

                G.phase = Phase.Play;
                yield return PlayPhase(p);
                if (G.over) yield break;

                G.phase = Phase.Discard;
                yield return DiscardPhase(p);
                G.phase = Phase.End;
                EndPhase(p);
                G.phase = Phase.None;
                AdvanceTurn();
                yield return null;
            }
            G.phase = Phase.None;
        }

        void ResetTurn(Player p)
        {
            p.killsThisTurn = 0;
            p.wineBonus = false;
            p.wineUsed = false;
            p.killBonusTurn = 0;
            p.drawBonusTurn = 0;
            p.unlimitedKill = false;
            p.guardShield = false;
            p.firstGuard = false;
            p.skipPlay = false;
            p.skipDraw = false;
        }

        void AdvanceTurn()
        {
            G.turn = (G.turn + 1) % G.players.Count;
            if (G.turn == 0) G.round++;
        }

        public void Draw(Player p, int n)
        {
            for (int i = 0; i < n; i++)
            {
                if (G.deck.Count == 0)
                {
                    if (G.discard.Count == 0) return;
                    for (int k = 0; k < G.discard.Count; k++) G.deck.Add(G.discard[k]);
                    G.discard.Clear();
                    for (int k = G.deck.Count - 1; k > 0; k--)
                    {
                        int j = Random.Range(0, k + 1);
                        Card t = G.deck[k]; G.deck[k] = G.deck[j]; G.deck[j] = t;
                    }
                    G.AddLog("牌堆重洗。");
                }
                p.hand.Add(G.deck[0]);
                G.deck.RemoveAt(0);
            }
        }

        Card DrawOne()
        {
            if (G.deck.Count == 0) return null;
            Card c = G.deck[0];
            G.deck.RemoveAt(0);
            return c;
        }

        IEnumerator StartPhase(Player p)
        {
            if (p.hero == null) yield break;
            string tpl = p.hero.prepTpl;
            string nm = p.hero.prepName;
            if (string.IsNullOrEmpty(tpl)) yield break;
            yield return null;

            if (tpl == "mend")
            {
                if (p.hp < p.maxHp) { p.hp++; G.AddLog(p.Name + " 准备技【" + nm + "】回复 1 点体力。"); }
            }
            else if (tpl == "gain")
            {
                Draw(p, 1);
                G.AddLog(p.Name + " 准备技【" + nm + "】摸 1 张牌。");
            }
            else if (tpl == "peek")
            {
                Card c = DrawOne();
                if (c != null)
                {
                    if (c.IsRed) { p.hand.Add(c); G.AddLog(p.Name + " 准备技【" + nm + "】观星得红牌【" + c.name + "】，收入手中。"); }
                    else { G.deck.Add(c); G.AddLog(p.Name + " 准备技【" + nm + "】观星为黑牌，置于牌堆底。"); }
                }
            }
            else if (tpl == "boost")
            {
                p.killBonusTurn += 1;
                G.AddLog(p.Name + " 准备技【" + nm + "】本回合【杀】伤害 +1。");
            }
            else if (tpl == "guard")
            {
                p.guardShield = true;
                G.AddLog(p.Name + " 准备技【" + nm + "】获得 1 次伤害减免护盾。");
            }
            else if (tpl == "dredge")
            {
                if (G.discard.Count > 0)
                {
                    Card c = G.discard[G.discard.Count - 1];
                    G.discard.RemoveAt(G.discard.Count - 1);
                    p.hand.Add(c);
                    G.AddLog(p.Name + " 准备技【" + nm + "】从弃牌堆取回【" + c.name + "】。");
                }
            }
        }

        Card Judge(Player p)
        {
            Card c = DrawOne();
            if (c == null) return null;
            G.discard.Add(c);
            G.AddLog("判定：" + c.SuitSym + c.ValueName + "（" + (c.IsRed ? "红" : "黑") + "）");
            return c;
        }

        IEnumerator JudgePhase(Player p)
        {
            if (p.delays.Count == 0) yield break;
            List<Card> list = new List<Card>(p.delays);
            p.delays.Clear();

            for (int i = 0; i < list.Count; i++)
            {
                Card d = list[i];
                yield return null;
                Card j = Judge(p);
                if (j == null) continue;

                if (d.name == "五雷轰顶")
                {
                    bool hit = (j.suit == Suit.Spade && j.value >= 2 && j.value <= 9);
                    if (hit) { yield return Damage(p, 3, null, d); }
                    else
                    {
                        int next = (p.seat + 1) % G.players.Count;
                        G.players[next].delays.Add(d);
                        G.AddLog("【五雷轰顶】未命中，移至 " + G.players[next].Name + "。");
                    }
                }
                else if (d.name == "紧箍咒")
                {
                    if (j.suit != Suit.Heart) { p.skipPlay = true; G.AddLog(p.Name + " 被【紧箍咒】困住，跳过出牌阶段。"); }
                }
                else if (d.name == "断粮阻援")
                {
                    if (j.suit != Suit.Club) { p.skipDraw = true; G.AddLog(p.Name + " 被【断粮阻援】影响，跳过摸牌阶段。"); }
                }
                G.discard.Add(d);
            }
        }

        IEnumerator DrawPhase(Player p)
        {
            if (p.skipDraw)
            {
                p.skipDraw = false;
                G.AddLog(p.Name + " 跳过摸牌阶段。");
                yield break;
            }
            int n = 2 + p.drawBonusTurn + Skills.ExtraDraw(p);
            Draw(p, n);
            G.AddLog(p.Name + " 摸 " + n + " 张牌。");
            yield return null;
        }

        public int KillLimit(Player p)
        {
            int n = 1;
            if (Skills.HasSkill(p, "liangren")) n++;
            if (p.unlimitedKill) n = 99;
            if (p.weapon != null && p.weapon.killUnlimited) n = 99;
            return n;
        }

        IEnumerator PlayPhase(Player p)
        {
            if (p.skipPlay)
            {
                p.skipPlay = false;
                G.AddLog(p.Name + " 跳过出牌阶段。");
                yield break;
            }

            if (p.human)
            {
                while (true)
                {
                    if (G.over) yield break;
                    ActCard = null; ActTarget = null; ActEnd = false; ActSkill = null;
                    ValidTargets.Clear();
                    Pending = Pending.Play;
                    Hint = "出牌阶段：点击手牌使用，或点「结束出牌」";
                    WaitHuman = true;
                    while (WaitHuman) yield return null;
                    Pending = Pending.None;

                    if (ActEnd) break;
                    if (ActSkill != null) { string sk = ActSkill; ActSkill = null; yield return UseActive(p, sk, ActTarget); continue; }
                    Card card = ActCard;
                    Player tgt = ActTarget;
                    if (card == null) continue;
                    yield return UseCard(p, card, tgt);
                }
            }
            else
            {
                while (true)
                {
                    if (G.over) yield break;
                    yield return null;

                    Card heal = Skills.FindByName(p, "回春丹");
                    if (heal != null && p.hp < p.maxHp) { yield return UseCard(p, heal, null); continue; }

                    Card equip = AiPickEquip(p);
                    if (equip != null) { yield return UseCard(p, equip, null); continue; }

                    Card kill = Skills.FindKill(p);
                    if (kill != null && p.noKillTurns <= 0 && p.killsThisTurn < KillLimit(p))
                    {
                        Player t = AiPickTarget(p, true);
                        if (t != null) { yield return UseCard(p, kill, t); continue; }
                    }

                    Card trick = Skills.FindUsableTrick(p);
                    if (trick != null)
                    {
                        Player t = AiPickTarget(p, false);
                        if (t != null || !NeedsTarget(trick)) { yield return UseCard(p, trick, t); continue; }
                    }
                    break;
                }
            }
        }

        Card AiPickEquip(Player p)
        {
            for (int i = 0; i < p.hand.Count; i++)
            {
                Card c = p.hand[i];
                if (c.type != CardType.Equip) continue;
                if (c.sub == "weapon" && (p.weapon == null || c.range > p.weapon.range)) return c;
                if (c.sub == "armor" && p.armor == null) return c;
                if (c.sub == "horse" && p.horseAtk == null && (c.name == "筋斗云" || c.name == "避水金睛兽")) return c;
                if (c.sub == "horse" && p.horseDef == null && (c.name == "白龙马" || c.name == "金毛犼")) return c;
            }
            return null;
        }

        Player AiPickTarget(Player p, bool forKill)
        {
            List<Player> cands = new List<Player>();
            for (int i = 0; i < G.players.Count; i++)
            {
                Player t = G.players[i];
                if (!t.Alive || t == p) continue;
                if (forKill && Distance(p, t) > AttackRange(p)) continue;
                if (IsEnemy(p, t)) cands.Add(t);
            }
            if (cands.Count == 0) return null;
            cands.Sort(delegate (Player a, Player b) { return a.hp.CompareTo(b.hp); });
            return cands[0];
        }

        bool IsEnemy(Player a, Player b)
        {
            if (G.mode == GameMode.Team3v3 || G.mode == GameMode.Dungeon) return a.team != b.team;
            if (a.id == Identity.Lord || a.id == Identity.Loyal) return b.id == Identity.Rebel || b.id == Identity.Spy;
            if (a.id == Identity.Rebel) return b.id == Identity.Lord || b.id == Identity.Loyal;
            return true;
        }

        public int Distance(Player a, Player b)
        {
            int raw = Mathf.Abs(a.seat - b.seat);
            int n = G.players.Count;
            int d = Mathf.Min(raw, n - raw);
            d += Skills.DistanceOut(b);
            d -= Skills.DistanceIn(a);
            return Mathf.Max(1, d);
        }

        public int AttackRange(Player p)
        {
            int r = p.weapon != null && p.weapon.range > 0 ? p.weapon.range : 1;
            r += Skills.RangeBonus(p);
            return r;
        }

        public bool NeedsTarget(Card c)
        {
            if (c.type == CardType.Kill) return true;
            if (c.type == CardType.Delay) return true;
            if (c.type != CardType.Trick) return false;
            string n = c.name;
            return n == "大圣偷桃" || n == "打翻丹炉" || n == "斗法" || n == "隔岸观火" || n == "火攻" || n == "铁索连环" || n == "借宝伤人";
        }

        public List<int> TargetsOf(Player src, Card c)
        {
            List<int> list = new List<int>();
            for (int i = 0; i < G.players.Count; i++)
            {
                Player t = G.players[i];
                if (!t.Alive) continue;
                if (c.type == CardType.Kill)
                {
                    if (t == src) continue;
                    if (Distance(src, t) > AttackRange(src)) continue;
                }
                else if (c.name == "大圣偷桃" || c.name == "断粮阻援")
                {
                    if (t == src) continue;
                    if (Distance(src, t) > 1) continue;
                }
                list.Add(i);
            }
            return list;
        }

        IEnumerator UseCard(Player src, Card card, Player tgt)
        {
            src.hand.Remove(card);
            string t = tgt != null ? ("→ " + tgt.Name) : "";
            G.AddLog(src.Name + " 使用【" + card.name + "】" + t);
            AddFx(src.seat, card.SuitSym + card.ValueName + " " + card.name, 2);
            yield return null;

            if (card.type == CardType.Equip) { Equip(src, card); yield break; }

            if (card.type == CardType.Kill)
            {
                Player real = tgt != null ? tgt : AiPickTarget(src, true);
                if (real == null) { G.discard.Add(card); yield break; }
                yield return ResolveKill(src, card, real);
                yield break;
            }

            if (card.type == CardType.Heal)
            {
                if (card.wine) { src.wineBonus = true; src.wineUsed = true; G.discard.Add(card); G.AddLog(src.Name + " 饮酒，本回合下一张【杀】伤害 +1。"); yield break; }
                int before = src.hp;
                src.hp = Mathf.Min(src.maxHp, src.hp + 1 + Skills.HealBonus(src));
                G.discard.Add(card);
                AddFx(src.seat, "+" + (src.hp - before), 1);
                G.AddLog(src.Name + " 回复体力至 " + src.hp + "/" + src.maxHp);
                yield break;
            }

            if (card.type == CardType.Delay)
            {
                Player real = tgt;
                if (real == null)
                {
                    List<int> ts = TargetsOf(src, card);
                    if (ts.Count > 0) real = G.players[ts[0]];
                }
                if (real != null) { real.delays.Add(card); G.AddLog("【" + card.name + "】置入 " + real.Name + " 的判定区。"); }
                else G.discard.Add(card);
                yield break;
            }

            if (card.type == CardType.Trick) { yield return ResolveTrick(src, card, tgt); yield break; }
            G.discard.Add(card);
        }

        void Equip(Player p, Card c)
        {
            if (c.sub == "weapon") { if (p.weapon != null) G.discard.Add(p.weapon); p.weapon = c; }
            else if (c.sub == "armor") { if (p.armor != null) G.discard.Add(p.armor); p.armor = c; }
            else if (c.name == "筋斗云" || c.name == "避水金睛兽") { if (p.horseAtk != null) G.discard.Add(p.horseAtk); p.horseAtk = c; }
            else { if (p.horseDef != null) G.discard.Add(p.horseDef); p.horseDef = c; }
            G.AddLog(p.Name + " 装备【" + c.name + "】");
        }

        IEnumerator ResolveKill(Player src, Card card, Player tgt)
        {
            src.killsThisTurn++;

            if (!Skills.KillUnblockable(src, card, tgt))
            {
                yield return AskDodge(tgt, card);
                if (_dodged)
                {
                    G.discard.Add(card);
                    yield return null;
                    yield break;
                }
            }

            int dmg = 1 + Skills.KillDamageBonus(src, card, tgt) + src.killBonusTurn;
            if (src.wineBonus) { dmg++; src.wineBonus = false; }
            G.discard.Add(card);
            yield return Damage(tgt, dmg, src, card);
            if (tgt.Alive) Skills.OnKillHit(G, src, tgt, card);
        }

        IEnumerator AskJinchan(Player tgt, Player src)
        {
            _jinchan = false;
            Card jc = Skills.FindByName(tgt, "金蝉脱壳");
            if (jc == null) yield break;

            if (tgt.human)
            {
                Pending = Pending.Jinchan;
                Hint = "被【锦囊】指定：点【金蝉脱壳】抵消，或点「放弃」";
                WaitHuman = true;
                while (WaitHuman) yield return null;
                Pending = Pending.None;
            }
            else
            {
                if (tgt.hand.Count >= 3)
                {
                    yield return null;
                    tgt.hand.Remove(jc);
                    G.discard.Add(jc);
                    _jinchan = true;
                    G.AddLog(tgt.Name + " 使用【金蝉脱壳】抵消。");
                }
            }
        }

        IEnumerator AskDodge(Player p, Card kill)
        {
            _dodged = false;
            Card d = Skills.FindDodge(p, kill);
            if (d == null) yield break;

            if (p.human)
            {
                Pending = Pending.Dodge;
                Hint = "【" + kill.name + "】来袭：点【闪】抵消，或点「放弃」";
                WaitHuman = true;
                while (WaitHuman) yield return null;
                Pending = Pending.None;
            }
            else
            {
                yield return null;
                p.hand.Remove(d);
                G.discard.Add(d);
                _dodged = true;
                G.AddLog(p.Name + " 打出【闪】抵消。");
            }
        }

        public IEnumerator Damage(Player tgt, int amount, Player src, Card card)
        {
            int final = Skills.ModifyDamage(tgt, amount, src, card);
            if (tgt.guardShield && final > 0) { final -= 1; tgt.guardShield = false; G.AddLog(tgt.Name + " 的护盾减免 1 点伤害。"); }
            if (final <= 0)
            {
                G.AddLog("对 " + tgt.Name + " 的伤害被完全免除。");
                yield break;
            }
            tgt.hp -= final;
            AddFx(tgt.seat, "-" + final, 0);
            G.AddLog(tgt.Name + " 受到 " + final + " 点伤害，体力 " + tgt.hp + "/" + tgt.maxHp);
            yield return null;
            Skills.OnDamaged(G, tgt, src, final);
            if (tgt.hp <= 0) yield return Dying(tgt, src);
        }

        IEnumerator Dying(Player p, Player src)
        {
            while (p.hp <= 0)
            {
                Card heal = Skills.FindHeal(p);
                if (heal == null) break;

                if (p.human)
                {
                    _rescued = false;
                    Pending = Pending.Dying;
                    Hint = "濒死：点【回春丹】或【酒】自救，或点「放弃」";
                    WaitHuman = true;
                    while (WaitHuman) yield return null;
                    Pending = Pending.None;
                    if (!_rescued) break;
                }
                else
                {
                    yield return null;
                    p.hand.Remove(heal);
                    G.discard.Add(heal);
                    p.hp += 1;
                    G.AddLog(p.Name + " 使用【" + heal.name + "】自救，体力 " + p.hp);
                }
            }
            if (p.hp <= 0) yield return Death(p, src);
        }

        IEnumerator Death(Player p, Player src)
        {
            p.dead = true;
            p.revealed = true;
            G.AddLog("💀 " + p.Name + " 阵亡，身份是 " + IdName(p.id) + "。");
            for (int i = 0; i < p.hand.Count; i++) G.discard.Add(p.hand[i]);
            p.hand.Clear();
            if (p.weapon != null) { G.discard.Add(p.weapon); p.weapon = null; }
            if (p.armor != null) { G.discard.Add(p.armor); p.armor = null; }
            if (p.horseAtk != null) { G.discard.Add(p.horseAtk); p.horseAtk = null; }
            if (p.horseDef != null) { G.discard.Add(p.horseDef); p.horseDef = null; }
            p.delays.Clear();

            CheckWin();
            if (!G.over && src != null && src.Alive && p.id == Identity.Rebel)
            {
                Draw(src, 3);
                G.AddLog(src.Name + " 击杀反贼，摸三张牌。");
            }
            yield return null;
        }

        void CheckWin()
        {
            if (G.mode == GameMode.Team3v3 || G.mode == GameMode.Dungeon)
            {
                bool t0 = false, t1 = false;
                for (int i = 0; i < G.players.Count; i++)
                {
                    Player p = G.players[i];
                    if (!p.Alive) continue;
                    if (p.team == 0) t0 = true; else t1 = true;
                }
                if (!t0) { G.over = true; G.winner = "敌方"; G.AddLog("对局结束：敌方胜利。"); }
                else if (!t1) { G.over = true; G.winner = "我方"; G.AddLog("对局结束：我方胜利。"); }
                return;
            }

            bool lordAlive = false, rebelAlive = false, spyAlive = false, loyalAlive = false;
            for (int i = 0; i < G.players.Count; i++)
            {
                Player p = G.players[i];
                if (!p.Alive) continue;
                if (p.id == Identity.Lord) lordAlive = true;
                if (p.id == Identity.Loyal) loyalAlive = true;
                if (p.id == Identity.Rebel) rebelAlive = true;
                if (p.id == Identity.Spy) spyAlive = true;
            }

            if (!lordAlive)
            {
                G.over = true;
                if (spyAlive && !rebelAlive && !loyalAlive) G.winner = "内奸";
                else G.winner = "反贼";
                G.AddLog("对局结束：" + G.winner + "胜利。");
                return;
            }
            if (!rebelAlive && !spyAlive)
            {
                G.over = true;
                G.winner = "主公";
                G.AddLog("对局结束：主公与忠臣胜利。");
            }
        }

        IEnumerator DiscardPhase(Player p)
        {
            int limit = HandLimit(p);
            if (p.hand.Count <= limit) yield break;

            if (!p.human)
            {
                while (p.hand.Count > limit && p.hand.Count > 0)
                {
                    Card worst = p.hand[0];
                    for (int i = 1; i < p.hand.Count; i++) if (p.hand[i].value < worst.value) worst = p.hand[i];
                    p.hand.Remove(worst);
                    G.discard.Add(worst);
                }
                G.AddLog(p.Name + " 弃牌至 " + limit + " 张。");
                yield break;
            }

            _discards.Clear();
            Pending = Pending.Discard;
            UpdateDiscardHint();
            WaitHuman = true;
            while (WaitHuman) yield return null;
            Pending = Pending.None;

            for (int i = 0; i < _discards.Count; i++)
            {
                p.hand.Remove(_discards[i]);
                G.discard.Add(_discards[i]);
                G.AddLog(p.Name + " 弃置【" + _discards[i].name + "】");
            }
            _discards.Clear();
        }

        public void UpdateDiscardHint()
        {
            Player me = G.me;
            int need = me.hand.Count - HandLimit(me);
            Hint = "弃牌阶段：需弃 " + need + " 张，已选 " + _discards.Count + " 张。点手牌选择/取消，选够后点「确认弃牌」";
        }

        public void ConfirmDiscard()
        {
            if (Pending != Pending.Discard) return;
            Player me = G.me;
            int need = me.hand.Count - HandLimit(me);
            if (_discards.Count < need) { UpdateDiscardHint(); return; }
            WaitHuman = false;
        }

        public int HandLimit(Player p)
        {
            int n = Mathf.Max(0, p.hp);
            n += Skills.HandLimitBonus(p);
            return n;
        }

        void EndPhase(Player p)
        {
            if (Skills.HasSkill(p, "tianming") || Skills.HasSkill(p, "yaochi") || Skills.HasSkill(p, "qizou"))
            {
                if (p.hand.Count < p.hp) Draw(p, p.hp - p.hand.Count);
            }
            if (Skills.HasSkill(p, "kuixing") || Skills.HasSkill(p, "jiaoyin")) Draw(p, 1);
            if (p.noKillTurns > 0) p.noKillTurns--;
        }

        IEnumerator ResolveTrick(Player src, Card c, Player tgt)
        {
            string n = c.name;
            G.discard.Add(c);

            bool single = (n == "大圣偷桃" || n == "打翻丹炉" || n == "斗法" || n == "隔岸观火" || n == "火攻" || n == "借宝伤人");
            if (single && tgt != null && tgt != src)
            {
                yield return AskJinchan(tgt, src);
                if (_jinchan) yield break;
            }

            if (n == "身外身法") { Draw(src, 2); G.AddLog(src.Name + " 摸 2 张牌。"); yield break; }

            if (n == "大圣偷桃")
            {
                if (tgt != null && tgt.hand.Count > 0)
                {
                    Card stolen = tgt.hand[Random.Range(0, tgt.hand.Count)];
                    tgt.hand.Remove(stolen);
                    src.hand.Add(stolen);
                    G.AddLog(src.Name + " 获得 " + tgt.Name + " 一张手牌。");
                }
                yield break;
            }

            if (n == "打翻丹炉")
            {
                if (tgt != null && tgt.hand.Count > 0)
                {
                    Card d = tgt.hand[Random.Range(0, tgt.hand.Count)];
                    tgt.hand.Remove(d);
                    G.discard.Add(d);
                    G.AddLog("弃置 " + tgt.Name + " 一张手牌。");
                }
                yield break;
            }

            if (n == "甘露回春")
            {
                List<Player> alive = G.AliveList();
                for (int i = 0; i < alive.Count; i++)
                    alive[i].hp = Mathf.Min(alive[i].maxHp, alive[i].hp + 1);
                G.AddLog("所有存活角色回复 1 点体力。");
                yield break;
            }

            if (n == "佛光普照")
            {
                List<Player> alive = G.AliveList();
                for (int i = 0; i < alive.Count; i++)
                {
                    Card d = DrawOne();
                    if (d != null) alive[i].hand.Add(d);
                }
                G.AddLog("亮出 " + alive.Count + " 张牌，依次各取一张。");
                yield break;
            }

            if (n == "群妖围攻")
            {
                List<Player> alive = G.AliveList();
                for (int i = 0; i < alive.Count; i++)
                {
                    Player p = alive[i];
                    if (p == src) continue;
                    Card k = Skills.FindKill(p);
                    if (k != null) { p.hand.Remove(k); G.discard.Add(k); G.AddLog(p.Name + " 打出【杀】应对。"); yield return null; }
                    else yield return Damage(p, 1, src, c);
                }
                yield break;
            }

            if (n == "天罗地网")
            {
                List<Player> alive = G.AliveList();
                for (int i = 0; i < alive.Count; i++)
                {
                    Player p = alive[i];
                    if (p == src) continue;
                    Card d = Skills.FindDodge(p, null);
                    if (d != null) { p.hand.Remove(d); G.discard.Add(d); G.AddLog(p.Name + " 打出【闪】应对。"); yield return null; }
                    else yield return Damage(p, 1, src, c);
                }
                yield break;
            }

            if (n == "斗法")
            {
                if (tgt == null) yield break;
                Player cur = tgt; Player other = src;
                int guard = 0;
                while (guard < 20)
                {
                    guard++;
                    Card k = Skills.FindKill(cur);
                    if (k == null) { yield return Damage(cur, 1, other, c); break; }
                    cur.hand.Remove(k); G.discard.Add(k);
                    G.AddLog(cur.Name + " 打出【杀】。");
                    Player tmp = cur; cur = other; other = tmp;
                    yield return null;
                }
                yield break;
            }

            if (n == "隔岸观火")
            {
                List<Player> alive = G.AliveList();
                if (alive.Count < 2) yield break;
                Player a = tgt != null ? tgt : alive[0];
                Player b = null;
                for (int i = 0; i < alive.Count; i++) if (alive[i] != a) { b = alive[i]; break; }
                if (b == null) yield break;
                Card ca = SkillPickCard(a);
                Card cb = SkillPickCard(b);
                if (ca == null || cb == null) yield break;
                G.AddLog("比牌：" + a.Name + " " + ca.SuitSym + ca.ValueName + " vs " + b.Name + " " + cb.SuitSym + cb.ValueName);
                if (ca.value == cb.value) yield return Damage(src, 1, null, c);
                else if (ca.value < cb.value) yield return Damage(a, 1, src, c);
                else yield return Damage(b, 1, src, c);
                yield break;
            }

            if (n == "铁索连环")
            {
                if (tgt != null) { tgt.chained = !tgt.chained; G.AddLog(tgt.Name + (tgt.chained ? " 被横置。" : " 解除横置。")); }
                yield break;
            }

            if (n == "火攻")
            {
                if (tgt == null || tgt.hand.Count == 0) yield break;
                Card shown = tgt.hand[Random.Range(0, tgt.hand.Count)];
                G.AddLog(tgt.Name + " 展示【" + shown.name + "】" + shown.SuitSym);
                Card same = null;
                for (int i = 0; i < src.hand.Count; i++)
                    if (src.hand[i].suit == shown.suit) { same = src.hand[i]; break; }
                if (same != null)
                {
                    src.hand.Remove(same);
                    G.discard.Add(same);
                    yield return Damage(tgt, 1, src, c);
                }
                yield break;
            }

            if (n == "借宝伤人")
            {
                if (tgt == null) yield break;
                Card k = Skills.FindKill(tgt);
                if (k != null) { tgt.hand.Remove(k); G.discard.Add(k); G.AddLog(tgt.Name + " 打出【杀】。"); }
                else if (tgt.weapon != null) { G.discard.Add(tgt.weapon); tgt.weapon = null; G.AddLog(tgt.Name + " 的武器被收走。"); }
                yield break;
            }
            yield break;
        }

        Card SkillPickCard(Player p)
        {
            if (p.hand.Count == 0) return null;
            return p.hand[Random.Range(0, p.hand.Count)];
        }

        public void ChooseHand(int idx)
        {
            Player me = G.me;
            if (idx < 0 || idx >= me.hand.Count) return;
            Card c = me.hand[idx];

            if (Pending == Pending.Play)
            {
                if (c.IsKill && me.noKillTurns > 0) { Hint = "你本回合不能使用【杀】。"; return; }
                if (c.IsKill && me.killsThisTurn >= KillLimit(me)) { Hint = "本回合【杀】次数已用完。"; return; }
                if (NeedsTarget(c))
                {
                    ActCard = c;
                    ValidTargets.Clear();
                    ValidTargets.AddRange(TargetsOf(me, c));
                    if (ValidTargets.Count == 0) { Hint = "【" + c.name + "】当前没有合法目标。"; return; }
                    Pending = Pending.Target;
                    Hint = "选择目标（" + c.name + "）";
                }
                else
                {
                    ActCard = c;
                    ActTarget = null;
                    WaitHuman = false;
                }
            }
            else if (Pending == Pending.Dodge)
            {
                if (c.type == CardType.Dodge)
                {
                    me.hand.Remove(c);
                    G.discard.Add(c);
                    _dodged = true;
                    G.AddLog(me.Name + " 打出【闪】。");
                    WaitHuman = false;
                }
            }
            else if (Pending == Pending.Discard)
            {
                if (_discards.Contains(c)) _discards.Remove(c);
                else
                {
                    int need = me.hand.Count - HandLimit(me);
                    if (_discards.Count < need) _discards.Add(c);
                }
                UpdateDiscardHint();
            }
            else if (Pending == Pending.Jinchan)
            {
                if (c.name == "金蝉脱壳")
                {
                    me.hand.Remove(c);
                    G.discard.Add(c);
                    _jinchan = true;
                    G.AddLog(me.Name + " 使用【金蝉脱壳】抵消。");
                    WaitHuman = false;
                }
            }
            else if (Pending == Pending.Dying)
            {
                if (c.type == CardType.Heal)
                {
                    me.hand.Remove(c);
                    G.discard.Add(c);
                    me.hp += 1;
                    _rescued = true;
                    G.AddLog(me.Name + " 使用【" + c.name + "】自救，体力 " + me.hp);
                    WaitHuman = false;
                }
            }
        }

        public void ChooseTarget(int seat)
        {
            if (Pending != Pending.Target) return;
            if (!ValidTargets.Contains(seat)) return;
            ActTarget = G.players[seat];
            Pending = Pending.None;
            ValidTargets.Clear();
            WaitHuman = false;
        }

        public void EndPlay()
        {
            if (Pending != Pending.Play) return;
            ActEnd = true;
            Pending = Pending.None;
            WaitHuman = false;
        }

        public void CancelTarget()
        {
            if (Pending != Pending.Target) return;
            Pending = Pending.Play;
            ValidTargets.Clear();
            ActCard = null;
            Hint = "出牌阶段：点击手牌使用，或点「结束出牌」";
        }

        public void GiveUpDodge()
        {
            if (Pending != Pending.Dodge) return;
            _dodged = false;
            Pending = Pending.None;
            WaitHuman = false;
        }

        public void GiveUpJinchan()
        {
            if (Pending != Pending.Jinchan) return;
            _jinchan = false;
            Pending = Pending.None;
            WaitHuman = false;
        }

        public void GiveUpRescue()
        {
            if (Pending != Pending.Dying) return;
            _rescued = false;
            Pending = Pending.None;
            WaitHuman = false;
        }

        public void UseSkill(string key)
        {
            if (Pending != Pending.Play) return;
            ActSkill = key;
            WaitHuman = false;
        }

        Card PickCost(Player p, string cost)
        {
            for (int i = 0; i < p.hand.Count; i++)
            {
                Card c = p.hand[i];
                if (cost == "card" || cost == "card2") return c;
                if (cost == "redCard" && c.IsRed) return c;
                if (cost == "blackCard" && c.IsBlack) return c;
                if (cost == "diamond" && c.suit == Suit.Diamond) return c;
                if (cost == "equip" && c.type == CardType.Equip) return c;
            }
            return null;
        }

        public IEnumerator UseActive(Player p, string key, Player tgt)
        {
            if (key == "lim") { yield return UseLimit(p); yield break; }
            SkillData sk = null;
            for (int i = 0; i < p.hero.skills.Length; i++) if (p.hero.skills[i].key == key) sk = p.hero.skills[i];
            if (sk == null) yield break;

            if (sk.cost != null && sk.cost != "")
            {
                Card cost = PickCost(p, sk.cost);
                if (cost == null) { G.AddLog("【" + sk.name + "】资源不足，无法发动。"); yield break; }
                p.hand.Remove(cost);
                G.discard.Add(cost);
            }
            G.AddLog(p.Name + " 发动【" + sk.name + "】");
            yield return null;

            string eff = Skills.ActiveEffect(key);
            List<Player> alive;
            int i2;

            if (eff == "dmg1")
            {
                if (tgt == null) tgt = AiPickTarget(p, false);
                if (tgt == null) yield break;
                yield return Damage(tgt, 1, p, null);
            }
            else if (eff == "draw2" || eff == "drawself2") Draw(p, 2);
            else if (eff == "heal1")
            {
                if (tgt == null) tgt = p;
                tgt.hp = Mathf.Min(tgt.maxHp, tgt.hp + 1);
            }
            else if (eff == "healall")
            {
                alive = G.AliveList();
                for (i2 = 0; i2 < alive.Count; i2++) alive[i2].hp = Mathf.Min(alive[i2].maxHp, alive[i2].hp + 1);
            }
            else if (eff == "steal1")
            {
                if (tgt != null && tgt.hand.Count > 0)
                {
                    Card c = tgt.hand[Random.Range(0, tgt.hand.Count)];
                    tgt.hand.Remove(c);
                    p.hand.Add(c);
                }
            }
            else if (eff == "discard1")
            {
                if (tgt != null && tgt.hand.Count > 0)
                {
                    Card c = tgt.hand[Random.Range(0, tgt.hand.Count)];
                    tgt.hand.Remove(c);
                    G.discard.Add(c);
                }
            }
            else if (eff == "discard2")
            {
                if (tgt != null)
                {
                    for (i2 = 0; i2 < 2 && tgt.hand.Count > 0; i2++)
                    {
                        Card c = tgt.hand[0];
                        tgt.hand.Remove(c);
                        G.discard.Add(c);
                    }
                }
            }
            else if (eff == "bind") { if (tgt != null) tgt.noKillTurns = 1; }
            else if (eff == "flip") { if (tgt != null) tgt.flipNext = true; }
            else if (eff == "drawall")
            {
                alive = G.AliveList();
                for (i2 = 0; i2 < alive.Count; i2++) Draw(alive[i2], 1);
            }
            else if (eff == "unlimited") p.unlimitedKill = true;
            else if (eff == "peek")
            {
                Card c = DrawOne();
                if (c != null) { if (c.IsRed) p.hand.Add(c); else G.deck.Add(c); }
            }
            else if (eff == "stealequip")
            {
                if (tgt != null)
                {
                    if (tgt.weapon != null) { p.weapon = tgt.weapon; tgt.weapon = null; }
                    else if (tgt.armor != null) { p.armor = tgt.armor; tgt.armor = null; }
                }
            }
            else if (eff == "demandkill")
            {
                alive = G.AliveList();
                for (i2 = 0; i2 < alive.Count; i2++)
                {
                    Player q = alive[i2];
                    if (q == p) continue;
                    Card k = Skills.FindKill(q);
                    if (k != null) { q.hand.Remove(k); G.discard.Add(k); yield return null; }
                    else yield return Damage(q, 1, p, null);
                }
            }
        }

        public IEnumerator UseLimit(Player p)
        {
            if (p.hero == null || p.limitUsed || string.IsNullOrEmpty(p.hero.limitName)) yield break;
            p.limitUsed = true;
            G.AddLog(p.Name + " 发动限定技【" + p.hero.limitName + "】");
            yield return null;

            string tpl = p.hero.limitTpl;
            List<Player> alive = G.AliveList();
            int i;

            if (tpl == "dawn")
            {
                for (i = 0; i < alive.Count; i++) alive[i].hp = Mathf.Min(alive[i].maxHp, alive[i].hp + 1);
                Draw(p, 2);
            }
            else if (tpl == "smite")
            {
                for (i = 0; i < alive.Count; i++)
                {
                    Player q = alive[i];
                    if (q == p) continue;
                    yield return Damage(q, 1, p, null);
                }
            }
            else if (tpl == "summon")
            {
                for (i = 0; i < alive.Count; i++)
                {
                    Player q = alive[i];
                    if (q == p) continue;
                    Card k = Skills.FindKill(q);
                    if (k != null) { q.hand.Remove(k); G.discard.Add(k); yield return null; }
                    else yield return Damage(q, 1, p, null);
                }
            }
            else if (tpl == "muster") Draw(p, 4);
            else if (tpl == "purge")
            {
                for (i = 0; i < alive.Count; i++)
                {
                    Player q = alive[i];
                    if (q == p || q.hand.Count == 0) continue;
                    Card c = q.hand[Random.Range(0, q.hand.Count)];
                    q.hand.Remove(c);
                    G.discard.Add(c);
                }
            }
            else if (tpl == "bind")
            {
                for (i = 0; i < alive.Count; i++) if (alive[i] != p) alive[i].chained = true;
            }
            else if (tpl == "plunder")
            {
                int got = 0;
                for (i = 0; i < alive.Count && got < 3; i++)
                {
                    Player q = alive[i];
                    if (q == p || q.hand.Count == 0) continue;
                    Card c = q.hand[Random.Range(0, q.hand.Count)];
                    q.hand.Remove(c);
                    p.hand.Add(c);
                    got++;
                }
            }
            else if (tpl == "fury")
            {
                p.unlimitedKill = true;
                p.killBonusTurn += 1;
            }
        }
    }
}
