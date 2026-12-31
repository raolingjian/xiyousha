using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Xiyou
{
    public class GameUI
    {
        public Engine E = new Engine();
        Transform _root;
        GameObject _selectRoot, _battleRoot, _resultRoot;
        Transform _oppRow, _handRow, _skillRow;
        Text _hint, _log, _status, _resultText;
        Text _mainBtnText;
        Text _errText;
        FxLayer _fx = new FxLayer();
        bool _winPlayed;
        GameMode _mode = GameMode.Identity;
        string _hero1;
        string _sig = "";

        public void Init(Transform canvas, Transform audioHost)
        {
            _root = canvas;
            try { BuildSelect(); } catch (System.Exception ex) { Debug.LogError("[Xiyou] BuildSelect 失败: " + ex); }
            try { BuildBattle(); } catch (System.Exception ex) { Debug.LogError("[Xiyou] BuildBattle 失败: " + ex); }
            try { BuildResult(); } catch (System.Exception ex) { Debug.LogError("[Xiyou] BuildResult 失败: " + ex); }
            try { _fx.Init(canvas, audioHost); } catch (System.Exception ex) { Debug.LogError("[Xiyou] FxLayer 失败: " + ex); }
        }

        void BuildSelect()
        {
            if (_root == null) { Debug.LogError("[Xiyou] BuildSelect: canvas 为空"); return; }
            if (_selectRoot == null)
            {
                _selectRoot = UiKit.Panel(_root, "SelectScreen", new Color(0.06f, 0.05f, 0.12f));
                UiKit.Rect(_selectRoot, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            }
            UiKit.Clear(_selectRoot.transform);
            Catalog.Load();

            Text title = UiKit.Label(_selectRoot.transform, "西游英雄杀 · Unity 版", 38, new Color(1f, 0.85f, 0.4f), TextAnchor.MiddleCenter);
            UiKit.Rect(title.gameObject, 0f, 0.86f, 1f, 0.96f, 0f, 0f, 0f, 0f);

            string tip = ModeTip();
            Text sub = UiKit.Label(_selectRoot.transform, tip, 18, new Color(0.75f, 0.78f, 0.9f), TextAnchor.MiddleCenter);
            UiKit.Rect(sub.gameObject, 0f, 0.79f, 1f, 0.86f, 0f, 0f, 0f, 0f);

            GameMode[] modes = new GameMode[] { GameMode.Identity, GameMode.Dual, GameMode.Team3v3, GameMode.Dungeon };
            for (int i = 0; i < modes.Length; i++)
            {
                GameMode m = modes[i];
                Color bg = _mode == m ? new Color(0.65f, 0.45f, 0.15f) : new Color(0.18f, 0.2f, 0.3f);
                Button b = UiKit.Btn(_selectRoot.transform, Engine.ModeName(m), 15, bg, delegate
                {
                    _mode = m;
                    _hero1 = null;
                    BuildSelect();
                });
                UiKit.Rect(b.gameObject, 0.1f + i * 0.2f, 0.71f, 0.1f + i * 0.2f + 0.18f, 0.77f, 4f, 2f, 4f, 2f);
            }

            List<string> pool = Catalog.IdentityPool();
            List<string> picks = new List<string>();
            while (picks.Count < 3 && pool.Count > 0)
            {
                int i = Random.Range(0, pool.Count);
                picks.Add(pool[i]);
                pool.RemoveAt(i);
            }
            if (_hero1 != null && !picks.Contains(_hero1)) picks[0] = _hero1;

            for (int i = 0; i < picks.Count; i++)
            {
                HeroData h = Catalog.Hero(picks[i]);
                if (h == null) continue;
                float x = 0.06f + i * 0.3f;
                GameObject card = UiKit.Panel(_selectRoot.transform, "HeroCard", new Color(0.14f, 0.13f, 0.24f));
                UiKit.Rect(card, x, 0.16f, x + 0.26f, 0.68f, 0f, 0f, 0f, 0f);

                bool isMain = (_hero1 == picks[i]);
                Text nm = UiKit.Label(card.transform, h.name + "　" + CampName(h.camp) + "　体力 " + h.hp + (isMain ? "　★主将" : ""), 20, isMain ? new Color(1f, 0.85f, 0.4f) : Color.white, TextAnchor.UpperCenter);
                UiKit.Rect(nm.gameObject, 0f, 0.86f, 1f, 1f, 6f, 6f, 6f, 0f);

                string body = "";
                for (int k = 0; k < h.skills.Length; k++)
                    body += "【" + h.skills[k].name + "】" + h.skills[k].desc + "\n\n";
                if (!string.IsNullOrEmpty(h.limitName)) body += h.limitName + "\n";

                Text desc = UiKit.Label(card.transform, body, 12, new Color(0.85f, 0.87f, 0.95f), TextAnchor.UpperLeft);
                UiKit.Rect(desc.gameObject, 0f, 0.14f, 1f, 0.86f, 10f, 4f, 10f, 0f);

                string key = picks[i];
                Button b = UiKit.Btn(card.transform, isMain ? "已选为主将" : "选此武将", 17, isMain ? new Color(0.45f, 0.4f, 0.2f) : new Color(0.3f, 0.45f, 0.75f), delegate { PickHero(key); });
                UiKit.Rect(b.gameObject, 0f, 0f, 1f, 0.12f, 10f, 4f, 10f, 4f);
            }
        }

        string ModeTip()
        {
            if (_mode == GameMode.Dual)
            {
                if (_hero1 == null) return "双将对决 5 人 · 请选择主将（体力、限定技、准备技按主将计）";
                return "双将对决 5 人 · 已选主将 " + (_hero1 ?? "") + "，请选择副将（技能并入）";
            }
            if (_mode == GameMode.Team3v3) return "3v3 对抗 · 我方 3 人 vs 敌方 3 人，歼灭对方全队获胜";
            if (_mode == GameMode.Dungeon) return "降妖副本 · 我方 3 人 vs 妖魔 3 只（妖魔体力 +2）";
            return "身份场 5 人 · 1 主公 1 忠臣 2 反贼 1 内奸";
        }

        void PickHero(string key)
        {
            if (_mode == GameMode.Dual)
            {
                if (_hero1 == null) { _hero1 = key; BuildSelect(); return; }
                if (_hero1 == key) return;
                StartBattle(_hero1, _mode, key);
                return;
            }
            StartBattle(key, _mode, null);
        }

        static string CampName(string c)
        {
            if (c == "jun") return "君";
            if (c == "chen") return "臣";
            if (c == "min") return "民";
            return "妖";
        }

        void BuildBattle()
        {
            _battleRoot = UiKit.Panel(_root, "BattleScreen", new Color(0.05f, 0.06f, 0.1f));
            UiKit.Rect(_battleRoot, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);

            _status = UiKit.Label(_battleRoot.transform, "对局界面已创建，等待数据…", 18, new Color(1f, 0.88f, 0.5f), TextAnchor.MiddleLeft);
            UiKit.Rect(_status.gameObject, 0f, 0.92f, 1f, 1f, 14f, 0f, 14f, 0f);

            GameObject oppArea = UiKit.Panel(_battleRoot.transform, "OppArea", new Color(0f, 0f, 0f, 0f));
            UiKit.Rect(oppArea, 0f, 0.68f, 1f, 0.92f, 0f, 0f, 0f, 0f);
            _oppRow = oppArea.transform;

            GameObject logArea = UiKit.Panel(_battleRoot.transform, "LogArea", new Color(0f, 0f, 0f, 0.45f));
            UiKit.Rect(logArea, 0.02f, 0.34f, 0.98f, 0.66f, 0f, 0f, 0f, 0f);
            _log = UiKit.Label(logArea.transform, "", 14, new Color(0.85f, 0.88f, 0.95f), TextAnchor.LowerLeft);
            UiKit.Rect(_log.gameObject, 0f, 0f, 1f, 1f, 10f, 8f, 10f, 8f);

            _hint = UiKit.Label(_battleRoot.transform, "初始化中…", 17, new Color(0.6f, 1f, 0.7f), TextAnchor.MiddleCenter);
            UiKit.Rect(_hint.gameObject, 0f, 0.28f, 1f, 0.34f, 10f, 0f, 10f, 0f);

            GameObject handArea = UiKit.Panel(_battleRoot.transform, "HandArea", new Color(0f, 0f, 0f, 0.25f));
            UiKit.Rect(handArea, 0.02f, 0.1f, 0.98f, 0.28f, 0f, 0f, 0f, 0f);
            _handRow = handArea.transform;

            GameObject skillArea = UiKit.Panel(_battleRoot.transform, "SkillArea", new Color(0f, 0f, 0f, 0f));
            UiKit.Rect(skillArea, 0.02f, 0.03f, 0.72f, 0.1f, 0f, 0f, 0f, 0f);
            _skillRow = skillArea.transform;

            Button endBtn = UiKit.Btn(_battleRoot.transform, "结束出牌", 18, new Color(0.55f, 0.32f, 0.2f), delegate { OnMain(); });
            _mainBtnText = endBtn.GetComponentInChildren<Text>();
            UiKit.Rect(endBtn.gameObject, 0.74f, 0.03f, 0.87f, 0.1f, 0f, 0f, 6f, 0f);

            _errText = UiKit.Label(_battleRoot.transform, "", 16, new Color(1f, 0.45f, 0.45f), TextAnchor.UpperLeft);
            UiKit.Rect(_errText.gameObject, 0.02f, 0.34f, 0.98f, 0.66f, 6f, 4f, 6f, 4f);

            Button giveBtn = UiKit.Btn(_battleRoot.transform, "放弃", 18, new Color(0.3f, 0.3f, 0.38f), delegate
            {
                E.GiveUpDodge();
                E.GiveUpRescue();
                E.GiveUpJinchan();
                E.CancelTarget();
            });
            UiKit.Rect(giveBtn.gameObject, 0.88f, 0.03f, 0.98f, 0.1f, 0f, 0f, 0f, 0f);
        }

        void BuildResult()
        {
            _resultRoot = UiKit.Panel(_root, "ResultScreen", new Color(0f, 0f, 0f, 0.82f));
            UiKit.Rect(_resultRoot, 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
            _resultText = UiKit.Label(_resultRoot.transform, "", 30, Color.white, TextAnchor.MiddleCenter);
            UiKit.Rect(_resultText.gameObject, 0f, 0.4f, 1f, 0.72f, 20f, 0f, 20f, 0f);
            Button again = UiKit.Btn(_resultRoot.transform, "再来一局", 22, new Color(0.3f, 0.5f, 0.35f), delegate { ShowSelect(); });
            UiKit.Rect(again.gameObject, 0.4f, 0.24f, 0.6f, 0.34f, 0f, 0f, 0f, 0f);
        }

        void OnMain()
        {
            if (E.Pending == Pending.Discard) E.ConfirmDiscard();
            else E.EndPlay();
        }

        public void ShowSelect()
        {
            _hero1 = null;
            BuildSelect();
            _selectRoot.SetActive(true);
            _battleRoot.SetActive(false);
            _resultRoot.SetActive(false);
        }

        void StartBattle(string h1, GameMode mode, string h2)
        {
            E = new Engine();
            try { E.Begin(h1, mode, h2); }
            catch (System.Exception ex) { Debug.LogException(ex); ShowErr("开局失败：" + ex.Message); return; }
            if (_selectRoot != null) _selectRoot.SetActive(false);
            if (_resultRoot != null) _resultRoot.SetActive(false);
            if (_battleRoot == null) { Debug.LogError("[Xiyou] 对局界面未成功创建（见上一条 BuildBattle 日志）"); return; }
            _battleRoot.SetActive(true);
            _winPlayed = false;
            _sig = "";
            Refresh();
        }

        void ShowErr(string msg)
        {
            if (_errText != null) _errText.text = msg;
            XiyouBootstrap.LastError = msg;
            Debug.LogError("[Xiyou] " + msg);
        }

        public void Refresh()
        {
            if (_battleRoot == null || !_battleRoot.activeSelf) return;
            try
            {
                RefreshInner();
            }
            catch (System.Exception ex)
            {
                ShowErr("界面刷新异常：" + ex.GetType().Name + "\n" + ex.Message + "\n" + (ex.StackTrace ?? ""));
            }
        }

        void RefreshInner()
        {
            if (E.G.players.Count == 0 || E.G.me == null) { ShowErr("对局数据为空：配表可能未加载"); return; }
            string sig = BuildSig();
            if (sig != _sig) { _sig = sig; Rebuild(); }
            _fx.Consume(E.Fx);
            _fx.Tick(Time.deltaTime);
            UpdateLog();
            if (E.G.over)
            {
                _battleRoot.SetActive(false);
                _resultRoot.SetActive(true);
                if (!_winPlayed) { _winPlayed = true; _fx.PlayWin(); }
                _resultText.text = "对局结束\n" + E.G.winner + " 阵营胜利\n\n你的身份：" + Engine.IdName(E.G.me.id) + "\n你的武将：" + E.G.me.Name;
            }
        }

        string BuildSig()
        {
            Game g = E.G;
            string s = g.phase + "|" + g.turn + "|" + E.Pending + "|" + E.Hint + "|" + g.over + "|";
            for (int i = 0; i < g.players.Count; i++)
            {
                Player p = g.players[i];
                s += p.seat + ":" + p.hp + ":" + p.hand.Count + ":" + (p.dead ? 1 : 0) + ":" + (p.revealed ? 1 : 0) + ";";
            }
            for (int i = 0; i < g.me.hand.Count; i++) s += g.me.hand[i].id + ",";
            s += "|" + g.me.hp + "/" + g.me.maxHp + "|" + g.deck.Count;
            return s;
        }

        void UpdateLog()
        {
            if (_log == null) return;
            int n = E.G.log.Count;
            int from = n > 9 ? n - 9 : 0;
            string s = "";
            for (int i = from; i < n; i++) s += E.G.log[i] + "\n";
            _log.text = s;
        }

        void Rebuild()
        {
            try { RebuildCore(); }
            catch (System.Exception ex) { ShowErr("对局界面异常：" + ex); }
        }

        void RebuildCore()
        {
            Game g = E.G;
            Player act = g.players[g.turn];
            _status.text = "第 " + g.round + " 轮　当前行动：" + act.Name + (act == g.me ? "（你）" : "") +
                           "　阶段：" + PhaseName(g.phase) + "　你的身份：" + Engine.IdName(g.me.id) +
                           "　牌堆 " + g.deck.Count;

            _hint.text = E.Hint;
            if (_mainBtnText != null) _mainBtnText.text = E.Pending == Pending.Discard ? "确认弃牌" : "结束出牌";
            _hint.color = E.WaitHuman ? new Color(0.6f, 1f, 0.7f) : new Color(0.7f, 0.72f, 0.8f);

            UiKit.Clear(_oppRow);
            int idx = 0;
            for (int i = 0; i < g.players.Count; i++)
            {
                Player p = g.players[i];
                if (p == g.me) continue;
                int oppCount = Mathf.Max(1, g.players.Count - 1);
                float w = 1f / oppCount;
                float x = idx * w;
                idx++;

                bool selectable = E.Pending == Pending.Target && E.ValidTargets.Contains(p.seat);
                Color bg = selectable ? new Color(0.35f, 0.55f, 0.3f) : (p.dead ? new Color(0.18f, 0.18f, 0.2f) : new Color(0.14f, 0.15f, 0.22f));
                GameObject card = UiKit.Panel(_oppRow, "Opp", bg);
                UiKit.Rect(card, x, 0f, x + w - 0.004f, 1f, 3f, 6f, 3f, 6f);

                string idTxt;
                if (g.mode == GameMode.Team3v3 || g.mode == GameMode.Dungeon) idTxt = p.team == g.me.team ? "我方" : "敌方";
                else idTxt = p.revealed ? Engine.IdName(p.id) : "身份？";
                Text nm = UiKit.Label(card.transform, p.Name + "　" + idTxt, 16, p.dead ? new Color(0.5f, 0.5f, 0.5f) : Color.white, TextAnchor.UpperLeft);
                UiKit.Rect(nm.gameObject, 0f, 0.62f, 1f, 1f, 8f, 6f, 6f, 0f);

                Text hp = UiKit.Label(card.transform, "体力 " + p.hp + "/" + p.maxHp + "　手牌 " + p.hand.Count, 14, UiKit.HpColor(p.hp, p.maxHp), TextAnchor.MiddleLeft);
                UiKit.Rect(hp.gameObject, 0f, 0.3f, 1f, 0.62f, 8f, 0f, 6f, 0f);

                string eq = "";
                if (p.weapon != null) eq += p.weapon.name + " ";
                if (p.armor != null) eq += p.armor.name;
                Text eqt = UiKit.Label(card.transform, eq, 12, new Color(0.7f, 0.8f, 1f), TextAnchor.LowerLeft);
                UiKit.Rect(eqt.gameObject, 0f, 0f, 1f, 0.3f, 8f, 0f, 6f, 2f);

                int seat = p.seat;
                Image cardImg = card.GetComponent<Image>();
                cardImg.raycastTarget = true;
                Button b = card.AddComponent<Button>();
                b.targetGraphic = cardImg;
                b.onClick.AddListener(delegate { E.ChooseTarget(seat); });
            }

            UiKit.Clear(_handRow);
            for (int i = 0; i < g.me.hand.Count; i++)
            {
                Card c = g.me.hand[i];
                float x = i * (1f / Mathf.Max(6, g.me.hand.Count));
                float w = 1f / Mathf.Max(6, g.me.hand.Count);
                Color bg = c.IsRed ? new Color(0.45f, 0.18f, 0.18f) : new Color(0.16f, 0.16f, 0.22f);
                Button b = UiKit.Btn(_handRow, c.SuitSym + c.ValueName + "\n" + c.name, 13, bg, null);
                UiKit.Rect(b.gameObject, x, 0f, x + w - 0.004f, 1f, 2f, 4f, 2f, 4f);
                int handIdx = i;
                b.onClick.AddListener(delegate { E.ChooseHand(handIdx); });
                b.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleCenter;
            }

            UiKit.Clear(_skillRow);
            int si = 0;
            for (int i = 0; g.me.hero != null && g.me.hero.skills != null && i < g.me.hero.skills.Length; i++)
            {
                SkillData sk = g.me.hero.skills[i];
                if (sk.type != "active") continue;
                string key = sk.key;
                Button b = UiKit.Btn(_skillRow, sk.name, 15, new Color(0.22f, 0.3f, 0.5f), delegate { E.UseSkill(key); });
                UiKit.Rect(b.gameObject, si * 0.22f, 0f, si * 0.22f + 0.2f, 1f, 2f, 2f, 2f, 2f);
                si++;
            }
            if (!g.me.limitUsed && !string.IsNullOrEmpty(g.me.hero.limitName))
            {
                Button b = UiKit.Btn(_skillRow, g.me.hero.limitName, 15, new Color(0.5f, 0.35f, 0.15f), delegate { E.UseSkill("lim"); });
                UiKit.Rect(b.gameObject, si * 0.22f, 0f, si * 0.22f + 0.2f, 1f, 2f, 2f, 2f, 2f);
            }
        }

        static string PhaseName(Phase p)
        {
            if (p == Phase.Start) return "开始";
            if (p == Phase.Judge) return "判定";
            if (p == Phase.Draw) return "摸牌";
            if (p == Phase.Play) return "出牌";
            if (p == Phase.Discard) return "弃牌";
            if (p == Phase.End) return "结束";
            return "—";
        }
    }
}
