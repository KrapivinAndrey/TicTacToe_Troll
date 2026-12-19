using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FiveInARow
{
    public sealed class GameView : MonoBehaviour
    {
        [SerializeField] private GameRules rules = new GameRules();
        private GameState game;
        private bool started, rulesOpen, botThinking;
        private Cell? selected;
        private string notice = "";
        private float centerX, centerY = 2, zoom = 1;
        private Vector2 pressPoint;
        private bool dragging;
        private bool pressedBoard;
        private int cachedWidth, cachedHeight;
        private GUIStyle label, small, button, title, mark;
        private Texture2D white;
        private Font russianFont;
        private Rect boardRect;
        private int cellSize;

        private void OnValidate()
        {
            if (rules == null) rules = new GameRules();
            rules.MoveReach = Mathf.Max(1, rules.MoveReach);
            rules.ExplosionRadius = Mathf.Max(0, rules.ExplosionRadius);
            rules.TurnLimit = Mathf.Max(1, rules.TurnLimit);
            rules.StartHalfWidth = Mathf.Max(0, rules.StartHalfWidth);
            rules.StartMaxHeight = Mathf.Max(0, rules.StartMaxHeight);
        }

        private void Awake()
        {
            white = Texture2D.whiteTexture;
            russianFont = Resources.Load<Font>("DejaVuSans");
            NewGame();
        }

        private void NewGame()
        {
            game = new GameState(null, Mark.X, 0,
                PlayerPrefs.GetInt("fall_open", 0) == 1, PlayerPrefs.GetInt("blast_open", 0) == 1, rules);
            selected = null; centerX = 0; centerY = 2; zoom = 1;
            notice = "Выберите клетку, затем подтвердите ход";
            botThinking = false;
        }

        private void Update()
        {
            if (!started || rulesOpen || game.Outcome != Outcome.Playing || botThinking) return;
            float header = Screen.width < 600 ? 160 : 86;
            float footer = Screen.width < 600 ? 150 : 104;
            boardRect = new Rect(10, header, Screen.width - 20, Mathf.Max(80, Screen.height - header - footer));
            cellSize = Mathf.Clamp(Mathf.RoundToInt((Screen.width < 600 ? 38 : 46) * zoom), 26, 90);
            if (Input.touchCount >= 2)
            {
                var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                var oldA = a.position - a.deltaPosition; var oldB = b.position - b.deltaPosition;
                zoom = Mathf.Clamp(zoom * (Vector2.Distance(a.position, b.position) /
                    Mathf.Max(1, Vector2.Distance(oldA, oldB))), 0.7f, 1.8f);
                return;
            }
            if (Input.mouseScrollDelta.y != 0)
                zoom = Mathf.Clamp(zoom * (Input.mouseScrollDelta.y > 0 ? 1.1f : 0.91f), 0.7f, 1.8f);
        }

        private void HandleBoardEvent()
        {
            if (botThinking || game.Turn != Mark.X || game.Outcome != Outcome.Playing) return;
            var evt = Event.current;
            var point = evt.mousePosition;
            if (evt.type == EventType.MouseDown && evt.button == 0 && boardRect.Contains(point))
            {
                pressPoint = point;
                dragging = false;
                pressedBoard = true;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && pressedBoard)
            {
                var delta = point - pressPoint;
                if (delta.magnitude > 9) dragging = true;
                if (dragging)
                {
                    centerX -= delta.x / cellSize;
                    centerY += delta.y / cellSize;
                    centerY = Mathf.Max(0, centerY);
                    pressPoint = point;
                }
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && pressedBoard)
            {
                pressedBoard = false;
                if (!dragging && boardRect.Contains(point))
                {
                    var cell = ScreenToCell(point);
                    selected = cell;
                    notice = game.InvalidReason(cell) ?? $"X в {cell}: нажмите «Подтвердить»";
                }
                evt.Use();
            }
        }

        private Cell ScreenToCell(Vector2 point)
        {
            float mx = boardRect.center.x, my = boardRect.center.y;
            return new Cell(Mathf.RoundToInt(centerX + (point.x - mx) / cellSize),
                Mathf.RoundToInt(centerY + (my - point.y) / cellSize));
        }
        private Rect CellRect(Cell c)
        {
            float x = boardRect.center.x + (c.X - centerX) * cellSize;
            float y = boardRect.center.y + (centerY - c.Y) * cellSize;
            return new Rect(x - cellSize / 2f + 1, y - cellSize / 2f + 1, cellSize - 2, cellSize - 2);
        }

        public static Rect ClipCell(Rect viewport, Rect cell)
        {
            float left = Mathf.Max(viewport.xMin, cell.xMin);
            float top = Mathf.Max(viewport.yMin, cell.yMin);
            float right = Mathf.Min(viewport.xMax, cell.xMax);
            float bottom = Mathf.Min(viewport.yMax, cell.yMax);
            return right <= left || bottom <= top ? Rect.zero :
                new Rect(left - viewport.xMin, top - viewport.yMin, right - left, bottom - top);
        }

        private void OnGUI()
        {
            if (cachedWidth != Screen.width || cachedHeight != Screen.height)
            {
                cachedWidth = Screen.width; cachedHeight = Screen.height;
                int normal = Screen.width < 600 ? 16 : 20;
                label = new GUIStyle(GUI.skin.label) { fontSize = normal, alignment = TextAnchor.MiddleLeft, wordWrap = true };
                small = new GUIStyle(label) { fontSize = Screen.width < 600 ? 13 : 16 };
                title = new GUIStyle(label) { fontSize = Screen.width < 600 ? 26 : 34, fontStyle = FontStyle.Bold };
                button = new GUIStyle(GUI.skin.button) { fontSize = normal, wordWrap = true };
                mark = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(24, cellSize - 5),
                    fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                label.font = small.font = title.font = button.font = mark.font = russianFont;
            }
            GUI.color = new Color(0.1f, 0.14f, 0.19f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), white);
            GUI.color = Color.white;
            if (rulesOpen) { DrawRules(); return; }
            if (!started) { DrawStart(); return; }
            DrawGame();
        }

        private void DrawStart()
        {
            float w = Screen.width, h = Screen.height;
            GUI.Label(new Rect(24, h * 0.13f, w - 48, 80), "Пять в ряд", title);
            GUI.Label(new Rect(24, h * 0.30f, w - 48, 110),
                "Соберите пять X подряд. Машинный хранитель играет O. Откройте Падение и Взрыв прямо во время партии.", label);
            if (GUI.Button(new Rect(24, h * 0.59f, w - 48, 56), "Играть", button)) started = true;
            if (GUI.Button(new Rect(24, h * 0.59f + 68, w - 48, 50), "Лист правил", button)) rulesOpen = true;
            GUI.Label(new Rect(24, h - 54, w - 48, 44),
                $"Первый ход рядом с центром. Дальше — до {rules.MoveReach} клеток от любого знака.", small);
        }
        private void DrawRules()
        {
            int margin = Screen.width < 600 ? 16 : 32;
            if (GUI.Button(new Rect(margin, 14, 110, 42), "Назад", button)) rulesOpen = false;
            GUI.Label(new Rect(margin, 65, Screen.width - 2 * margin, 48), "Лист правил", title);
            var body = "Цель: пять X подряд по горизонтали, вертикали или диагонали.\n\n" +
                $"Земля: y = 0. Первый ход: x −{rules.StartHalfWidth}..{rules.StartHalfWidth}, y 0..{rules.StartMaxHeight}. Дальше: расстояние до любого знака не больше {rules.MoveReach} по x и y.\n\n" +
                (game.FallUnlocked ? "ПАДЕНИЕ ОТКРЫТО: горизонтальная четвёрка опускается до земли или опоры.\n\n" :
                    "ПАДЕНИЕ — закрыто. Замкните X в горизонтальную четвёрку.\n\n") +
                (game.BlastUnlocked ? $"ВЗРЫВ ОТКРЫТ: квадрат 2×2 удаляет оба цвета в пределах {rules.ExplosionRadius} клеток от квадрата.\n\n" :
                    "ВЗРЫВ — закрыт. Замкните X в квадрат 2×2.\n\n") +
                "Порядок: постановка → победа → открытия → Падение → Взрыв → победа → следующий ход. Открытия сохраняются.";
            GUI.Label(new Rect(margin, 120, Screen.width - 2 * margin, Screen.height - 135), body, small);
        }
        private void DrawGame()
        {
            float w = Screen.width, h = Screen.height;
            bool mobile = w < 600;
            float header = mobile ? 160 : 86, footer = mobile ? 150 : 104;
            boardRect = new Rect(10, header, w - 20, Mathf.Max(80, h - header - footer));
            cellSize = Mathf.Clamp(Mathf.RoundToInt((mobile ? 38 : 46) * zoom), 26, 90);
            HandleBoardEvent();
            mark.fontSize = Mathf.Max(22, cellSize - 7);
            GUI.Label(new Rect(14, 5, w - 120, 35), game.Outcome == Outcome.Playing
                ? (botThinking ? "Ход хранителя…" : "Ваш ход — X") : OutcomeText(), title);
            if (GUI.Button(new Rect(w - 106, 8, 92, 40), "Лист", button)) rulesOpen = true;
            GUI.Label(new Rect(14, 47, w - 20, mobile ? 62 : 34),
                $"Ход {game.Ply}/{rules.TurnLimit}   Падение: {(game.FallUnlocked ? "открыто" : "закрыто")}   Взрыв: {(game.BlastUnlocked ? "открыт" : "закрыт")}", small);
            GUI.color = new Color(0.14f, 0.19f, 0.25f); GUI.DrawTexture(boardRect, white);
            GUI.BeginGroup(boardRect);
            int minX = Mathf.FloorToInt(centerX - boardRect.width / cellSize / 2f) - 1;
            int maxX = Mathf.CeilToInt(centerX + boardRect.width / cellSize / 2f) + 1;
            int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - boardRect.height / cellSize / 2f) - 1);
            int maxY = Mathf.CeilToInt(centerY + boardRect.height / cellSize / 2f) + 1;
            MoveResult preview = null;
            if (selected.HasValue && game.InvalidReason(selected.Value) == null && !botThinking)
                preview = game.Copy().TryMove(selected.Value);
            for (int y = minY; y <= maxY; y++) for (int x = minX; x <= maxX; x++)
            {
                var c = new Cell(x, y); var rect = CellRect(c);
                var visible = ClipCell(boardRect, rect);
                if (visible.width <= 0 || visible.height <= 0) continue;
                Color fill = new Color(0.22f, 0.29f, 0.36f);
                if (preview != null && preview.BlastCorner.HasValue)
                {
                    var corner = preview.BlastCorner.Value;
                    if (x >= corner.X - rules.ExplosionRadius && x <= corner.X + 1 + rules.ExplosionRadius &&
                        y >= corner.Y - rules.ExplosionRadius && y <= corner.Y + 1 + rules.ExplosionRadius)
                        fill = new Color(0.43f, 0.22f, 0.24f);
                }
                if (preview != null && preview.FallTo != null && preview.FallTo.Contains(c))
                    fill = new Color(0.48f, 0.40f, 0.20f);
                if (selected.HasValue && selected.Value.Equals(c))
                    fill = game.InvalidReason(c) == null ? new Color(0.22f, 0.48f, 0.32f) : new Color(0.55f, 0.20f, 0.19f);
                if (c.Equals(game.LastMove) && game.Ply > 0) fill = new Color(0.43f, 0.39f, 0.24f);
                GUI.color = fill; GUI.DrawTexture(visible, white);
                if (game.Board.TryGetValue(c, out var owner))
                {
                    GUI.color = owner == Mark.X ? new Color(0.48f, 0.84f, 1f) : new Color(1f, 0.68f, 0.45f);
                    GUI.Label(new Rect(rect.x - boardRect.x, rect.y - boardRect.y, rect.width, rect.height),
                        owner == Mark.X ? "X" : "O", mark);
                }
            }
            GUI.color = new Color(0.64f, 0.47f, 0.27f);
            float groundY = CellRect(new Cell(0, 0)).yMax + 1;
            if (groundY < boardRect.yMax && groundY > boardRect.yMin)
                GUI.DrawTexture(new Rect(0, groundY - boardRect.yMin, boardRect.width,
                    Mathf.Min(4, boardRect.yMax - groundY)), white);
            GUI.EndGroup();
            GUI.color = Color.white;
            float baseY = h - footer + 5;
            GUI.Label(new Rect(14, baseY, w - 28, mobile ? 36 : 28), notice, small);
            float rowY = baseY + (mobile ? 38 : 31);
            float gap = 8, bw = (w - 28 - 2 * gap) / 3;
            if (GUI.Button(new Rect(14, rowY, bw, 48), "К игре", button))
            { centerX = game.Ply > 0 ? game.LastMove.X : 0; centerY = Mathf.Max(2, game.LastMove.Y); }
            if (GUI.Button(new Rect(14 + bw + gap, rowY, bw, 48), game.Outcome == Outcome.Playing ? "Отмена" : "Снова", button))
            { if (game.Outcome == Outcome.Playing) { selected = null; notice = "Выбор снят"; } else NewGame(); }
            if (GUI.Button(new Rect(14 + (bw + gap) * 2, rowY, bw, 48),
                game.Outcome == Outcome.Playing ? (mobile ? "Поставить" : "Подтвердить") : "Снова", button))
            {
                if (game.Outcome != Outcome.Playing) NewGame();
                else if (selected.HasValue && !botThinking && game.Turn == Mark.X) Commit(selected.Value);
            }
            if (mobile) GUI.Label(new Rect(14, h - 43, w - 28, 38), "Тяните поле · два пальца: масштаб", small);
        }
        private string OutcomeText() => game.Outcome == Outcome.XWins ? "Победа!" :
            game.Outcome == Outcome.OWins ? "Победил хранитель" : "Ничья";
        private void Commit(Cell at)
        {
            var result = game.TryMove(at);
            notice = result.Accepted ? $"X в {at}" : result.Message;
            selected = null;
            if (!result.Accepted) return;
            ApplyResult(result);
            if (game.Outcome == Outcome.Playing) StartCoroutine(BotTurn());
        }
        private void ApplyResult(MoveResult result)
        {
            if (result.UnlockedFall) { PlayerPrefs.SetInt("fall_open", 1); notice = "Открыто Падение! " + notice; }
            if (result.UnlockedBlast) { PlayerPrefs.SetInt("blast_open", 1); notice = "Открыт Взрыв! " + notice; }
            if (result.Fell) notice += " · Падение";
            if (result.Exploded) notice += $" · Взрыв: −{result.Removed}";
            if (game.Outcome != Outcome.Playing) notice = OutcomeText() + " · " + notice;
            if (result.UnlockedFall || result.UnlockedBlast) PlayerPrefs.Save();
        }
        private IEnumerator BotTurn()
        {
            botThinking = true;
            yield return new WaitForSeconds(0.35f);
            var threats = new HashSet<Cell>();
            int n = 0;
            foreach (var c in game.Candidates())
            {
                var probe = new GameState(game.Board.ToDictionary(p => p.Key, p => p.Value), Mark.X,
                    game.Ply, game.FallUnlocked, game.BlastUnlocked, rules);
                if (probe.TryMove(c).Outcome == Outcome.XWins) threats.Add(c);
                if (++n % 250 == 0) yield return null;
            }
            Cell best = default; int bestScore = int.MinValue;
            n = 0;
            foreach (var c in game.Candidates().OrderBy(p => p.Y).ThenBy(p => p.X))
            {
                var probe = game.Copy(); var result = probe.TryMove(c);
                int score = result.Outcome == Outcome.OWins ? 1000000 : 0;
                if (threats.Contains(c)) score += 100000;
                score += LineScore(probe.Board, c, Mark.O) * 100;
                score -= Math.Abs(c.X) + c.Y;
                if (score > bestScore) { bestScore = score; best = c; }
                if (++n % 250 == 0) yield return null;
            }
            if (n > 0 && game.Outcome == Outcome.Playing)
            {
                var result = game.TryMove(best);
                notice = $"O в {best}";
                ApplyResult(result);
            }
            botThinking = false;
        }
        private static int LineScore(IReadOnlyDictionary<Cell, Mark> board, Cell c, Mark mark)
        {
            int best = 0;
            int[,] axes = { { 1, 0 }, { 0, 1 }, { 1, 1 }, { 1, -1 } };
            for (int i = 0; i < 4; i++)
            {
                int length = 1;
                for (int sign = -1; sign <= 1; sign += 2)
                    for (int step = 1; step <= 4; step++)
                    {
                        if (!board.TryGetValue(new Cell(c.X + axes[i, 0] * step * sign,
                            c.Y + axes[i, 1] * step * sign), out var owner) || owner != mark) break;
                        length++;
                    }
                best = Math.Max(best, length);
            }
            return best;
        }
    }
}
