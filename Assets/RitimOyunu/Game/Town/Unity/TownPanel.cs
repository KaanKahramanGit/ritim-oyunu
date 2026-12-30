using System;
using RitimOyunu.Game.Sim;
using RitimOyunu.Game.Town.Sim;
using UnityEngine;

namespace RitimOyunu.Game.Town.Client
{
    /// <summary>Alttaki inşa menüsü: binalar, fiyatlar, altın ve son tıkın sonucu.</summary>
    [DefaultExecutionOrder(60)] // Simülasyon kurulduktan sonra
    public sealed class TownPanel : MonoBehaviour
    {
        private const float MessageSeconds = 2f;
        private const float BarHeight = 94f;

        private static readonly Color BackColor = new Color(0.11f, 0.12f, 0.12f, 0.92f);
        private static readonly Color SelectedColor = new Color(1f, 0.66f, 0.25f);
        private static readonly Color BadColor = new Color(1f, 0.52f, 0.36f);

        [SerializeField] private TownDriver town;

        private GUIStyle _button, _title, _line;
        private Action _pendingAction; // OnGUI içinde durum değiştirmek yerleşimi bozar; sonraki Update'te yapılır.
        private string _message = "";
        private Color _messageColor;
        private float _messageUntil;

        public void SetReferences(TownDriver townDriver) => town = townDriver;

        /// <summary>Arayüzün büyütmesi: 720 satırdan yüksek ekranlarda yazılar küçülmez.</summary>
        public static float Scale => Mathf.Max(1f, Screen.height / 720f);

        /// <summary>Menünün yeri, ölçeklenmiş GUI biriminde.</summary>
        private static Rect Bar
        {
            get
            {
                float scale = Scale;
                float screen = Screen.width / scale;
                float width = Mathf.Min(560f, screen - 16f);
                return new Rect((screen - width) / 2f, Screen.height / scale - BarHeight - 8f, width, BarHeight);
            }
        }

        /// <param name="screen">Ekran pikseli, sol alt köşe (0, 0).</param>
        public static bool IsOverUi(Vector2 screen) => Bar.Contains(new Vector2(screen.x, Screen.height - screen.y) / Scale);

        private void Start() => town.Town.Happened += OnHappened;

        private void OnDestroy()
        {
            if (town != null && town.Game != null) town.Town.Happened -= OnHappened;
        }

        private void Update()
        {
            Action action = _pendingAction;
            _pendingAction = null;
            action?.Invoke();
        }

        private void OnHappened(TownEvent happened)
        {
            switch (happened.Kind)
            {
                case TownEventKind.Placed: _messageUntil = 0f; break; // Konduğu görülüyor; eski uyarı kalmasın
                case TownEventKind.Rotated: Show("Bant çevrildi", Color.white); break;
                case TownEventKind.Cancelled: Show("Bekleyen bant iptal", Color.white); break;
                case TownEventKind.Demolished: Show("Yıkıldı", Color.white); break;
                default: Show(RefusalText(happened), BadColor); break;
            }
        }

        private void Show(string text, Color color)
        {
            _message = text;
            _messageColor = color;
            _messageUntil = Time.unscaledTime + MessageSeconds;
        }

        private static string RefusalText(TownEvent refused)
        {
            if (refused.Tool == TownTool.Demolish) return "Burada yıkılacak bir şey yok";
            switch (refused.Refusal)
            {
                case PlaceResult.NotOre: return "Maden yalnız cevhere kurulur";
                case PlaceResult.NoGold: return "Altın yetmiyor";
                default: return "Yer dolu";
            }
        }

        private void OnGUI()
        {
            if (_button == null)
            {
                _button = new GUIStyle(GUI.skin.button) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
                _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false };
                _line = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = false };
            }
            float scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            Rect bar = Bar;
            GUI.color = BackColor;
            GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = Color.white;

            TownSim sim = town.Town;
            float x = bar.x + 8f, width = bar.width - 16f;
            GUI.Label(new Rect(x, bar.y + 3f, 120f, 24f), $"Altın: {sim.Gold}", _title);
            GUI.Label(new Rect(x + 120f, bar.y + 5f, width - 120f, 22f),
                $"Maden: {sim.MineCount}    Gelen cevher: {sim.Ledger.Delivered}", _line);

            const int count = 5;
            const float gap = 4f;
            float buttonWidth = (width - gap * (count - 1)) / count;
            Rect Slot(int index) => new Rect(x + index * (buttonWidth + gap), bar.y + 28f, buttonWidth, 40f);
            int mine = sim.CostOf(BuildingKind.Mine), belt = sim.CostOf(BuildingKind.Belt);
            DrawTool(Slot(0), $"Maden\n{mine} altın", TownTool.Mine, sim.Gold >= mine);
            DrawTool(Slot(1), $"Bant\n{belt} altın", TownTool.Belt, sim.Gold >= belt);
            DrawTool(Slot(2), "Yık\ntam iade", TownTool.Demolish, true);
            GUI.enabled = false;
            GUI.Button(Slot(3), "Kule\nyakında", _button);
            GUI.Button(Slot(4), "Duvar\nyakında", _button);
            GUI.enabled = true;

            bool showMessage = Time.unscaledTime < _messageUntil;
            GUI.color = showMessage ? _messageColor : Color.white;
            GUI.Label(new Rect(x, bar.y + 70f, width, 22f), showMessage ? _message : Hint(), _line);
            GUI.color = Color.white;
        }

        private void DrawTool(Rect rect, string text, TownTool tool, bool affordable)
        {
            Color normal = GUI.backgroundColor;
            if (town.Selected == tool) GUI.backgroundColor = SelectedColor;
            GUI.enabled = affordable;
            if (GUI.Button(rect, text, _button)) _pendingAction = () => town.Select(tool);
            GUI.enabled = true;
            GUI.backgroundColor = normal;
        }

        private string Hint()
        {
            if (!town.AcceptsInput) return "Oyun durdu";
            if (town.TryGetPointedCell(out Cell cell) && town.Town.IsBelt(cell))
                return town.Selected == TownTool.Belt ? "Tıkla veya tekerlek: çevir. Sürükle: yönlendir" : "Tekerlek: çevir";
            switch (town.Selected)
            {
                case TownTool.Mine: return "Turuncu cevhere tıkla. Sağ tık: vazgeç";
                case TownTool.Belt: return "Tıkla ya da sürükle. Tekerlek: çevir. Sağ tık: vazgeç";
                case TownTool.Demolish: return "Yıkılacak binaya tıkla. Sağ tık: vazgeç";
                default: return "Bir bina seç";
            }
        }
    }
}
