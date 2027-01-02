using System;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Esya.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    public sealed partial class HaritaOyun
    {
        private Texture2D _equipmentArt, _weaponArt, _inventoryArt;
        private Vector2 _inventoryOrigin;
        private bool _crafting, _movingItem, _fromSlot;
        private int _sourceIndex = -1, _sourceRevision, _selectionRevision;
        private Vector2 _pressPoint, _grab;
        private int _lastClick = -1;
        private float _lastClickTime;
        private static readonly Color Bronze = new Color32(162, 119, 68, 255);
        private static readonly Color Inset = new Color32(16, 12, 12, 225);
        private static readonly Color Valid = new Color32(111, 207, 152, 255);
        private static readonly Color Invalid = new Color32(250, 98, 72, 255);
        private static readonly string[] SlotNames =
        { "Silah I", "Silah II", "Başlık", "Zırh", "Çizme", "Eldiven", "Yüzük", "Yüzük", "Kolye", "Kemer", "Can", "Mana" };
        private static readonly int[] SlotIcons = { 12, 13, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        private static readonly Rect[] SlotRects =
        {
            new Rect(25, 139, 82, 153), new Rect(411, 139, 82, 153),
            new Rect(119, 139, 64, 64), new Rect(335, 213, 64, 81),
            new Rect(119, 287, 64, 64), new Rect(119, 213, 64, 64),
            new Rect(37, 304, 58, 58), new Rect(423, 304, 58, 58),
            new Rect(335, 139, 64, 64), new Rect(335, 304, 64, 47),
            new Rect(119, 364, 64, 70), new Rect(335, 364, 64, 70)
        };

        private void PrepareInventory()
        {
            _equipmentArt = Resources.Load<Texture2D>("Harita/Equipment");
            _inventoryArt = Resources.Load<Texture2D>("Harita/Inventory");
            _weaponArt = Resources.Load<Texture2D>("Harita/Arsenal");
            ResetPointer();
            // Potions are personal. Start with both strapped in and the fitting kit in the bag.
            foreach (var item in _esyaAyar.Items)
                if (item.IsFlask) _esya.GiveToSlot(Ben, (int)(item.Kind == GearKind.Health ? GearSlot.Health : GearSlot.Mana), item);
            foreach (var item in _esyaAyar.Items)
                if (item.Wearable != GearKind.None && !item.IsFlask)
                {
                    // The trial kit always demonstrates all four tiers.
                    Rarity tier = item.Id switch
                    {
                        "kaya-zirh" or "safir" => Rarity.Rare,
                        "kaya-cizme" or "yakut" or "kaya-eldiven" => Rarity.Magic,
                        "ay-kolye" => Rarity.Unique,
                        _ => Rarity.Normal
                    };
                    _esya.GiveLoot(Ben, item, tier);
                }
            _sim.SetEquipment(Ben, EquipmentMask());
        }

        private int EquipmentMask()
        {
            int mask = 0;
            if (Esyam.Slots[(int)GearSlot.Health] != null) mask |= CombatSim.HealthBottle;
            if (Esyam.Slots[(int)GearSlot.Mana] != null) mask |= CombatSim.ManaBottle;
            return mask;
        }

        private void UseFlask(bool mana)
        {
            var result = _sim.CanDrink(Ben, mana);
            if (result == DrinkResult.Ready) Komut(Ben, mana ? CombatAction.DrinkMana : CombatAction.DrinkHealth);
            else if (result != DrinkResult.Dead) Mesaj(result switch
            {
                DrinkResult.Active => "İksirin etkisi sürüyor",
                DrinkResult.Full => mana ? "Manan dolu" : "Canın dolu",
                DrinkResult.Missing => "Önce iksiri tak  [I]",
                _ => "İksir yetersiz. Yaratık keserek doldur."
            }, 1.4f);
        }

        private void DrawFlaskBar(float x, float y)
        {
            for (int i = 0; i < 2; i++)
            {
                bool mana = i == 1;
                var state = mana ? Benim.ManaFlask : Benim.HealthFlask;
                bool worn = Esyam.Slots[(int)GearSlot.Health + i] != null;
                var box = new Rect(x + i * 48, y - 10, 44, 62);
                _alan.Add(box);
                Kutu(box, Inset);
                Cerceve(box, state.Left > 0 ? Altin : Bronze, 1);
                Icon(new Rect(box.x + 3, box.y + 2, 38, 38), 8 + i,
                    !worn ? .19f : state.Charge < dovusAyari.Combat.FlaskCost ? .45f : 1);
                Yazi(new Rect(box.x + 3, box.y, 15, 17), mana ? "6" : "5", 13, Kagit, TextAnchor.MiddleLeft, true);
                if (state.Left > 0)
                    Yazi(new Rect(box.x, box.y + 14, 44, 24), Math.Ceiling(state.Left / 60d).ToString(), 20, Color.white, TextAnchor.MiddleCenter, true);
                Yazi(new Rect(box.x, box.y + 38, 44, 16), worn ? "%" + state.Charge : "Boş", 12, Kagit, TextAnchor.MiddleCenter, true);
                if (!worn) continue;
                Kutu(new Rect(box.x + 2, box.yMax - 7, .4f * state.Charge, 5), mana ? Mavi : Kan);
                for (int n = 1; n < 5; ++n) Kutu(new Rect(box.x + 2 + 8 * n, box.yMax - 7, 1, 5), Inset);
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && box.Contains(Event.current.mousePosition))
                { UseFlask(mana); Event.current.Use(); }
            }
        }

        private static int ItemIcon(ItemSettings item)
        {
            if (item.Tool != ToolKind.None) return item.Tool == ToolKind.Rod ? 11 : 10;
            if (!item.IsWeapon)
                return item.Kind switch
                {
                    GearKind.Helmet => 0, GearKind.Body => 1, GearKind.Boots => 2, GearKind.Gloves => 3,
                    GearKind.Ring => item.Id == "safir" ? 5 : 4, GearKind.Necklace => 6, GearKind.Belt => 7,
                    GearKind.Health => 8, GearKind.Mana => 9, _ => 10
                };
            return item.Weapon.Type switch
            {
                WeaponType.Greatsword => 16, WeaponType.Axe => 13,
                WeaponType.Dagger or WeaponType.TwinBlades => 14,
                WeaponType.Mace => item.Weapon.Heats ? 15 : 18,
                WeaponType.Glove => 40, WeaponType.Rapier => 19, WeaponType.Scythe => 20,
                WeaponType.Spear => 21, WeaponType.Chain => item.Weapon.Leaps ? 17 : 22,
                WeaponType.Thrown => item.Weapon.ThrowCatches ? 17 : 13,
                WeaponType.Staff => 23, WeaponType.Halberd => 24, WeaponType.Whip => 25,
                WeaponType.Flask => 26, WeaponType.Book => 27,
                WeaponType.Instrument => item.Id switch { "savas-borusu" => 36, "tas-davul" => 37, "catlak-keman" => 38, _ => 28 },
                WeaponType.MixedKnife => item.Id == "suriken" ? 39 : 14,
                WeaponType.Bow => 29, WeaponType.Crossbow => 30, WeaponType.Gun => 31,
                WeaponType.Blowpipe => 32, WeaponType.Mortar => 33, WeaponType.Javelin => 34,
                WeaponType.Shield => 35, _ => 12
            };
        }

        // Boundaries of the hand-painted sprites, in source pixels. Row ends vary slightly.
        private static readonly int[] GearX = { 0, 312, 636, 940, 1254 }, GearY = { 0, 322, 615, 910, 1254 };
        private static readonly int[] ArmsX = { 0, 261, 507, 772, 1000, 1254 }, ArmsY = { 0, 263, 500, 752, 997, 1254 };
        private static Rect IconUV(int number)
        {
            bool gear = number < 16;
            int[] x = gear ? GearX : ArmsX, y = gear ? GearY : ArmsY;
            int cols = x.Length - 1, n = gear ? number : number - 16;
            int col = n % cols, row = n / cols;
            int left = x[col], right = x[col + 1];
            if (row == 0 && !gear)
            {
                if (col == 0) right = 282;
                if (col == 1) left = 282;
                if (col == 3) right = 1013;
                if (col == 4) left = 1013;
            }
            return Rect.MinMaxRect((left + 1) / 1254f, 1 - (y[row + 1] - 1) / 1254f,
                (right - 1) / 1254f, 1 - (y[row] + 1) / 1254f);
        }

        private void Icon(Rect box, int icon, float opacity = 1)
        {
            Rect uv = IconUV(icon);
            // Rotate slender blades along the long axis of their occupied cells.
            bool upright = box.height > box.width * 1.65f && (icon == 12 || icon == 19 || icon == 21 || icon == 32 || icon == 34);
            Matrix4x4 matrix = GUI.matrix;
            if (upright)
            {
                // Unity applies GUI.matrix to ungrouped coordinates.
                Vector3 pivot = box.center + _inventoryOrigin;
                GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, -37), Vector3.one)
                    * Matrix4x4.Translate(-pivot);
            }
            float factor = Mathf.Min(box.width / uv.width, box.height / uv.height) * (upright ? Mathf.Min(1.65f, .75f * box.height / box.width) : 1);
            Vector2 size = uv.size * factor;
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, opacity);
            GUI.DrawTextureWithTexCoords(new Rect(box.center - size / 2, size), icon < 16 ? _equipmentArt : _weaponArt, uv);
            GUI.color = old;
            if (upright) GUI.matrix = matrix;
        }

        /// <summary>Silahın ve aletin kendi resmi; resmi olmayan eşyada türünün simgesi. İnce uzun gözde resim dikine döner.</summary>
        private void ItemArt(Rect box, ItemSettings item, float opacity = 1)
        {
            int cell = EsyaHucre(item.Id);
            if (cell < 0) { Icon(box, ItemIcon(item), opacity); return; }
            bool upright = box.height > box.width * 1.4f && item.Tool != ToolKind.Lantern && (!item.IsWeapon || item.Weapon.Type != WeaponType.Flask);
            float side = upright ? Mathf.Min(box.height / 1.3f, box.width / .42f) : Mathf.Min(box.width, box.height);
            Matrix4x4 matrix = GUI.matrix;
            if (upright)
            {
                Vector3 pivot = box.center + _inventoryOrigin;
                GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, -45), Vector3.one) * Matrix4x4.Translate(-pivot);
            }
            EsyaSimge(new Rect(box.center.x - side / 2, box.center.y - side / 2, side, side), item, opacity);
            GUI.matrix = matrix;
        }

        private static Rect Pad(Rect r, float p) => new Rect(r.x + p, r.y + p, r.width - p * 2, r.height - p * 2);
        private void Rim(Rect r, Color color, bool raised)
        {
            Kutu(r, Inset);
            Cerceve(r, Color.black, 2);
            Cerceve(Pad(r, 2), color, raised ? 2 : 1);
            if (!raised) return;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign < 0 ? r.x : r.xMax - 8;
                Kutu(new Rect(x, r.y + 1, 8, 3), Altin);
                Kutu(new Rect(x, r.yMax - 4, 8, 3), Altin);
            }
        }

        private bool InventoryButton(Rect box, string title, bool active = false)
        {
            bool hover = box.Contains(Event.current.mousePosition);
            Rim(box, active || hover ? Altin : Bronze, active);
            Yazi(box, title, 14, hover || active ? Altin : Kagit, TextAnchor.MiddleCenter, true);
            return GUI.Button(box, GUIContent.none, GUIStyle.none);
        }

        private float Tile => Mathf.Min(468f / Esyam.Columns, 195f / Mathf.CeilToInt((float)Esyam.Capacity / Esyam.Columns));
        private Rect CellRect(int cell, ItemSettings item = null)
        {
            float tile = Tile;
            var (w, h) = item == null ? (1, 1) : item.Size;
            return new Rect(25 + tile * (cell % Esyam.Columns), 469 + tile * (cell / Esyam.Columns), w * tile, h * tile);
        }

        private void CantaEkrani()
        {
            _alan.Add(new Rect(0, 0, _gen, _yuk));
            Matrix4x4 old = GUI.matrix;
            float scale = Mathf.Min(Screen.height / 800f, Screen.width / 518f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float x = Screen.width / scale - 518, y = (Screen.height / scale - 800) / 2;
            _inventoryOrigin = new Vector2(x, y);
            GUI.BeginGroup(new Rect(x, y, 518, 800));
            GUI.DrawTexture(new Rect(0, 0, 518, 800), _inventoryArt);
            Yazi(new Rect(30, 53, 167, 38), "ENVANTER", 24, Altin, TextAnchor.MiddleCenter, true);
            if (InventoryButton(new Rect(322, 55, 118, 34), _crafting ? "Ekipman" : "Tezgâh, depo", _crafting))
            { _crafting = !_crafting; ResetPointer(); }
            if (InventoryButton(new Rect(449, 55, 40, 34), "×"))
            { CantaAcKapa(); GUI.EndGroup(); GUI.matrix = old; return; }

            if (_selectionRevision != Esyam.Revision) _goz = -1;
            if (_sourceIndex >= 0 && (_sourceRevision != Esyam.Revision || !Application.isFocused && !Application.isBatchMode)) ResetPointer();
            Event ev = Event.current;
            Vector2 mouse = ev.mousePosition;
            int slot = -1, bag = -1, occupied = 0;
            ItemSettings hover = null, held = _sourceIndex < 0 ? null : _fromSlot ? Esyam.Slots[_sourceIndex] : Esyam.Bag[_sourceIndex];
            if (_crafting) hover = BaseSayfasi(mouse);
            else
            {
                DrawFitting();
                for (int i = 0; i < SlotRects.Length; i++)
                {
                    Rect box = SlotRects[i];
                    ItemSettings item = Esyam.Slots[i];
                    bool over = box.Contains(mouse), active = Benim.Hand == i;
                    if (over) { slot = i; hover = item; }
                    bool accepts = _movingItem && Inventory.Accepts(i, held) && !Esyam.InFight;
                    Color rim = accepts ? Valid : _movingItem && over ? Invalid : item != null && item.CanRoll ? TierColor(item) : over || active ? Altin : Bronze;
                    Rim(box, rim, active || over || accepts);
                    Rect imageBox = Pad(box, 5);
                    if (i < 2 || item == null || item.IsFlask) imageBox.height -= 12;
                    if (item == null) Icon(imageBox, SlotIcons[i], .36f);
                    else ItemArt(imageBox, item, _movingItem && _fromSlot && _sourceIndex == i ? .3f : 1);
                    if (i < 2 || item == null || item.IsFlask)
                    {
                        string label = SlotNames[i];
                        if (item != null && item.IsFlask)
                            label = (i == (int)GearSlot.Health ? "5   %" + Benim.HealthFlask.Charge : "6   %" + Benim.ManaFlask.Charge);
                        Yazi(new Rect(box.x, box.yMax - 22, box.width, 19), label, 12, active ? Altin : Kagit, TextAnchor.MiddleCenter, true);
                    }
                }
            }

            for (int i = 0; i < Esyam.Capacity; i++)
            {
                Rect box = CellRect(i);
                Kutu(box, new Color(.035f, .028f, .026f, .78f));
                Cerceve(box, Alfa(Bronze, .36f), 1);
            }
            for (int i = 0; i < Esyam.Bag.Count; i++)
            {
                var item = Esyam.Bag[i];
                Rect box = CellRect(Esyam.Cell(i), item);
                occupied += item.Size.W * item.Size.H;
                bool over = box.Contains(mouse);
                if (over) { bag = i; hover = item; }
                Color tier = item.CanRoll ? TierColor(item) : Bronze;
                Kutu(Pad(box, 1), Color.Lerp(new Color32(15, 12, 16, 250), tier, item.CanRoll && item.Tier != Rarity.Normal ? .19f : .085f));
                Cerceve(Pad(box, 1), Alfa(tier, over || i == _goz ? 1 : .78f), over || i == _goz ? 2 : 1);
                ItemArt(Pad(box, 3), item, _movingItem && !_fromSlot && _sourceIndex == i ? .25f : 1);
            }

            Yazi(new Rect(27, 440, 160, 26), "ÇANTA     " + occupied + " / " + Esyam.Capacity, 14, Altin, TextAnchor.MiddleLeft, true);
            string hint = Esyam.InFight ? "Ekipman kilitli" : "Sürükle veya çift tıkla";
            Yazi(new Rect(195, 440, 296, 26), hint, 14, Esyam.InFight ? Invalid : Kagit, TextAnchor.MiddleRight);
            bool inside = new Rect(25, 469, Tile * Esyam.Columns, Tile * Mathf.CeilToInt((float)Esyam.Capacity / Esyam.Columns)).Contains(mouse);
            int cell = -1;
            if (_movingItem && inside)
            {
                int col = Mathf.Clamp(Mathf.FloorToInt((mouse.x - 25) / Tile - _grab.x), 0, Esyam.Columns - held.Size.W);
                int row = Mathf.Clamp(Mathf.FloorToInt((mouse.y - 469) / Tile - _grab.y), 0, (Esyam.Capacity - 1) / Esyam.Columns + 1 - held.Size.H);
                cell = row * Esyam.Columns + col;
                bool fits = Esyam.Fits(held, cell, _fromSlot ? -1 : _sourceIndex) && (!_fromSlot || !Esyam.InFight);
                var dest = CellRect(cell, held);
                Kutu(dest, Alfa(fits ? Valid : Invalid, .28f));
                Cerceve(dest, fits ? Valid : Invalid);
            }
            HandleInventoryPointer(ev, slot, bag, cell, hover);

            string resources = Liste(_canta);
            if (resources.Length > 63) resources = resources.Substring(0, 60) + "…";
            Yazi(new Rect(27, 673, 462, 24), "Kaynaklar   ·   " + resources, resources.Length > 45 ? 12 : 14, Kagit, TextAnchor.MiddleLeft);
            if (_goz >= 0 && _goz < Esyam.Bag.Count)
            {
                var selected = Esyam.Bag[_goz];
                Yazi(new Rect(28, 705, 235, 32), selected.Name, 16, TierColor(selected), TextAnchor.MiddleLeft, true);
                if (selected.Kind != GearKind.None && InventoryButton(new Rect(277, 705, 98, 32), "Tak"))
                    QueueTransfer(ItemAction.Equip, _goz, Esyam.AutoSlot(selected, Benim.Hand));
                if (!selected.IsFlask && _crafting && _depoSayfa && Esyam.AtBase)
                {
                    if (InventoryButton(new Rect(383, 705, 108, 32), "Depoya koy")) EsyaKomut(ItemAction.Store, _goz);
                }
                else if (!selected.IsFlask && InventoryButton(new Rect(383, 705, 108, 32), "Yere bırak"))
                    QueueTransfer(ItemAction.Drop, _goz, 0);
            }
            else
            {
                Yazi(new Rect(26, 706, 200, 30), "Dışarı sürükle: yere bırak", 14, Kagit, TextAnchor.MiddleLeft);
                if (!_mac && InventoryButton(new Rect(280, 704, 210, 34), "Deneme eşyaları al")) HepsiniVer();
            }
            Yazi(new Rect(26, 748, 466, 27), _mesajBitis > Time.unscaledTime && _mesaj.Length < 61 ? _mesaj : "5  Can iksiri       6  Mana iksiri       X  El değiştir", 14, Altin, TextAnchor.MiddleCenter);
            GUI.EndGroup();
            if (x > 330)
            {
                float left = (x - 280) / 2;
                Kutu(new Rect(left - 6, 733, 292, 54), Inset);
                Cubuk(new Rect(left, 739, 280, 19), (float)(Benim.Health / _sim.MaxHealth(Ben)), Kan);
                Cubuk(new Rect(left, 761, 280, 19), (float)(Benim.Mana / _sim.MaxMana(Ben)), Mavi);
                Yazi(new Rect(left, 739, 280, 19), $"Can   {Benim.Health:0} / {_sim.MaxHealth(Ben):0}", 13, Kagit, TextAnchor.MiddleCenter, true);
                Yazi(new Rect(left, 761, 280, 19), $"Mana   {Benim.Mana:0} / {_sim.MaxMana(Ben):0}", 13, Kagit, TextAnchor.MiddleCenter, true);
            }
            if (_movingItem && held != null)
                ItemArt(new Rect(x + mouse.x - 33, y + mouse.y - 33, 66, 66), held, .94f);
            else if (hover != null)
                ItemTip(hover, x, y + mouse.y, _crafting && !_depoSayfa && bag < 0);
            GUI.matrix = old;
        }

        private void ResetPointer()
        {
            _sourceIndex = _lastClick = -1;
            _movingItem = false;
        }

        private void QueueTransfer(ItemAction action, int index, int slot, int cell = -1)
        {
            _esya.Submit(new ItemCommand(_esya.Tick, Ben, action, index, slot, cell, Esyam.Revision));
        }

        private void HandleInventoryPointer(Event ev, int slot, int bag, int cell, ItemSettings hover)
        {
            if (ev.type == EventType.MouseDown && ev.button == 1)
            { ResetPointer(); _goz = -1; ev.Use(); return; }
            if (ev.button != 0) return;
            if (ev.type == EventType.MouseDown && (slot >= 0 || bag >= 0))
            {
                if (hover == null) { ResetPointer(); return; }
                _fromSlot = slot >= 0;
                _sourceIndex = _fromSlot ? slot : bag;
                _sourceRevision = Esyam.Revision;
                _pressPoint = ev.mousePosition;
                _grab = _fromSlot ? new Vector2((hover.Size.W - 1) * .5f, (hover.Size.H - 1) * .5f)
                    : Vector2Int.FloorToInt((_pressPoint - CellRect(Esyam.Cell(bag)).position) / Tile);
                ev.Use();
            }
            if (_sourceIndex < 0) return;
            if (ev.type == EventType.MouseDrag)
            {
                if ((ev.mousePosition - _pressPoint).sqrMagnitude > 16) _movingItem = true;
                ev.Use();
            }
            if (ev.type != EventType.MouseUp) return;
            int source = _sourceIndex;
            if (_movingItem)
            {
                if (slot >= 0)
                {
                    ItemSettings item = _fromSlot ? Esyam.Slots[source] : Esyam.Bag[source];
                    if (!Inventory.Accepts(slot, item)) Mesaj("Bu eşya burada kullanılamaz", 2);
                    else if (!_fromSlot) QueueTransfer(ItemAction.Equip, source, slot);
                    else if (source != slot) QueueTransfer(ItemAction.SwapSlots, slot, source);
                }
                else if (cell >= 0)
                {
                    if (_fromSlot) QueueTransfer(ItemAction.Unequip, 0, source, cell);
                    else QueueTransfer(ItemAction.Move, source, 0, cell);
                }
                else if (ev.mousePosition.x < 0) // panelin dışına sürüklenen yere bırakılır
                {
                    if (_fromSlot) QueueTransfer(ItemAction.DropHand, 0, source);
                    else QueueTransfer(ItemAction.Drop, source, 0);
                }
                ResetPointer();
            }
            else if (source == (_fromSlot ? slot : bag) && hover != null)
            {
                int key = _fromSlot ? slot : bag + SlotRects.Length;
                bool twice = _lastClick == key && _selectionRevision == Esyam.Revision && Time.unscaledTime - _lastClickTime < .36f;
                _lastClickTime = Time.unscaledTime;
                _selectionRevision = Esyam.Revision;
                _goz = bag;
                _lastClick = twice ? -1 : key;
                if (twice)
                {
                    if (_fromSlot) QueueTransfer(ItemAction.Unequip, 0, slot);
                    else if (hover.Kind == GearKind.None) Mesaj("Bu alet çantadayken çalışır", 2);
                    else QueueTransfer(ItemAction.Equip, bag, Esyam.AutoSlot(hover, Benim.Hand));
                }
            }
            _sourceIndex = -1;
            ev.Use();
        }

        /// <summary>Ekipmanın yerinde base'in tezgâhı ya da deposu açılır; çanta altta hep görünür.</summary>
        private ItemSettings BaseSayfasi(Vector2 fare)
        {
            ItemSettings bak = null;
            if (InventoryButton(new Rect(25, 102, 112, 27), "Tezgâh", !_depoSayfa)) _depoSayfa = false;
            if (InventoryButton(new Rect(143, 102, 112, 27), "Depo", _depoSayfa)) _depoSayfa = true;
            if (InventoryButton(new Rect(381, 102, 112, 27), "Kaynak ver")) DenemeKaynak(); // deneme
            if (_depoSayfa) DepoEkrani(25, 133, 468, fare, ref bak); else TezgahEkrani(25, 133, 468, fare, ref bak);
            return bak;
        }

        private static Color TierColor(ItemSettings item) => item.Tier switch
        {
            Rarity.Magic => new Color32(108, 167, 255, 255),
            Rarity.Rare => new Color32(255, 220, 65, 255),
            Rarity.Unique => new Color32(255, 138, 57, 255),
            _ => Color.white
        };

        /// <summary>Aynı modlar tek satırda toplanır: "×2" kaç kez geldiği, "★" içinde kusursuz mod olduğudur.</summary>
        private static string ModText(ModTotal total) =>
            ModText(total.Sum) + (total.Count > 1 ? "  ×" + total.Count : "") + (total.Sum.IsPerfect ? "  ★" : "");

        private static string ModText(ItemMod mod) => mod.Stat switch
        {
            ModStat.Health => $"+{mod.Value} azami can",
            ModStat.Mana => $"+{mod.Value} azami mana",
            ModStat.Stamina => $"+{mod.Value} azami stamina",
            ModStat.Regen => $"+%{mod.Value} stamina yenilenmesi",
            ModStat.Guard => $"−%{mod.Value} alınan zehir dışı hasar",
            ModStat.Speed => $"+%{mod.Value} hareket hızı",
            ModStat.Haste => $"+%{mod.Value} saldırı hızı",
            ModStat.Block => $"−%{mod.Value} blok stamina bedeli",
            ModStat.Dodge => $"+%{mod.Value} atılma mesafesi",
            ModStat.VenomWard => $"−%{mod.Value} alınan zehir hasarı",
            ModStat.Pressure => $"+%{mod.Value} stamina hasarı",
            ModStat.Finisher => $"+%{mod.Value} tükenmiş hedeflere hasar",
            ModStat.Melee => $"+%{mod.Value} yakın dövüş hasarı",
            ModStat.Projectile => $"+%{mod.Value} ok ve mermi hasarı",
            ModStat.Spell => $"+%{mod.Value} büyü hasarı",
            ModStat.Poison => $"+%{mod.Value} zehir hasarı",
            ModStat.Fire => $"−%{mod.Value} alınan ateş hasarı",
            ModStat.Cold => $"−%{mod.Value} alınan soğuk hasarı",
            ModStat.Lightning => $"−%{mod.Value} alınan yıldırım hasarı",
            ModStat.ManaRegen => $"+%{mod.Value} mana yenilenmesi",
            ModStat.HealthRegen => $"+%{mod.Value} can yenilenmesi",
            ModStat.CastSpeed => $"+%{mod.Value} büyü hızı",
            ModStat.Cooldown => $"−%{mod.Value} bekleme süresi",
            ModStat.ManaCost => $"−%{mod.Value} mana bedeli",
            ModStat.Area => $"+%{mod.Value} alan genişliği",
            ModStat.Duration => $"+%{mod.Value} güçlendirme süresi",
            ModStat.Heal => $"+%{mod.Value} verilen iyileştirme",
            ModStat.Buff => $"+%{mod.Value} güçlendirme etkisi",
            ModStat.Shield => $"+%{mod.Value} kalkan gücü",
            ModStat.DodgeCost => $"−%{mod.Value} atılma bedeli",
            ModStat.Travel => $"+%{mod.Value} savaş dışı hız",
            ModStat.Steady => $"−%{mod.Value} sendeleme süresi",
            ModStat.FlaskPower => $"+%{mod.Value} iksir gücü",
            ModStat.FlaskCharge => $"+%{mod.Value} iksir dolumu",
            ModStat.CreatureDamage => $"+%{mod.Value} yaratıklara hasar",
            ModStat.KillHeal => $"Öldürünce +{mod.Value} can",
            ModStat.Luck => $"+%{mod.Value} nadir eşya şansı",
            ModStat.Gather => $"+%{mod.Value} toplama hızı",
            ModStat.Craft => $"+%{mod.Value} yapım hızı",
            ModStat.Extraction => $"+%{mod.Value} çıkış hızı",
            ModStat.Heavy => $"+%{mod.Value} ağır saldırı hasarı",
            ModStat.Gold => $"+{mod.Value} taşınan altın sınırı",
            ModStat.Sight => $"+%{mod.Value} sis görüşü",
            _ => ""
        };

        private void ItemTip(ItemSettings item, float edge, float y, bool recipe)
        {
            string desc = EsyaSayi(item) + item.Description;
            if (item.IsFlask)
            {
                var cfg = dovusAyari.Combat;
                string stat = item.Kind == GearKind.Mana ? "mana" : "can";
                desc = $"{cfg.FlaskSeconds} sn içinde {_sim.FlaskAmount(Ben)} {stat} yeniler. Her seviye +{cfg.FlaskPerLevel}.\nBir yudum %{cfg.FlaskCost} harcar. Yaratık başına %1–5 dolar. Etkisi sürerken tekrar içilmez.";
            }
            int slot = Esyam.AutoSlot(item, Benim.Hand);
            string kind = slot < 0 ? "Alet" : item.IsWeapon ? "Silah" : SlotNames[slot];
            Color color = item.CanRoll && !recipe ? TierColor(item) : Altin;
            if (item.CanRoll)
            {
                kind = (recipe ? "Tarif" : item.Tier.ToString()) + "   ·   " + kind;
                if (recipe) desc += "\nNadirlik üretimde belirlenir.";
                else if (item.Mods.Count == 0) desc += (desc.Length == 0 ? "" : "\n") + "Ek mod yok.";
            }
            _st.wordWrap = true; _st.fontSize = 14; _st.fontStyle = FontStyle.Normal;
            float descHeight = string.IsNullOrEmpty(desc) ? 0 : _st.CalcHeight(new GUIContent(desc), 278) + 7;
            float height = 90 + descHeight + item.ModTotals.Count * 21;
            _st.wordWrap = false;
            var box = new Rect(Mathf.Max(0, edge - 324), Mathf.Clamp(y - height / 2, 6, 794 - height), 312, height);
            Rim(box, color, true);
            ItemArt(new Rect(box.x + 14, box.y + 10, 54, 54), item);
            Yazi(new Rect(box.x + 78, box.y + 15, 222, 24), item.Name, item.Name.Length > 20 ? 15 : 18, color, TextAnchor.MiddleLeft, true);
            Yazi(new Rect(box.x + 78, box.y + 41, 222, 19), kind + "    ·    " + item.Size.W + " × " + item.Size.H, 13, Kagit);
            Kutu(new Rect(box.x + 17, box.y + 68, 278, 1), Bronze);
            if (descHeight > 0) Paragraf(box.x + 17, box.y + 77, 278, desc, 14, Kagit);
            for (int i = 0; i < item.ModTotals.Count; i++)
                Yazi(new Rect(box.x + 17, box.y + 76 + descHeight + i * 21, 278, 21), ModText(item.ModTotals[i]), 14, color, TextAnchor.MiddleLeft);
        }

        private void DrawFitting()
        {
            var idle = H("bekleme");
            int frame = idle.Yon(1)[(int)(_t * 1000 / idle.ms) % idle.n];
            float rows = _v.KlasAni[_secili].satir > 0 ? _v.KlasAni[_secili].satir : 16; // dokudaki satır sayısı
            var body = new Rect(134, 110, 250, 231);
            GUI.DrawTextureWithTexCoords(body, _c.HeroAtlas(_secili),
                new Rect(frame % 16 / 16f, 1 - (frame / 16 + .968f) / rows, 1 / 16f, .968f / rows));
            Yazi(new Rect(184, 352, 150, 26), _v.Klaslar[_secili].ad, 18, Altin, TextAnchor.MiddleCenter, true);
            Yazi(new Rect(184, 380, 150, 21), "Seviye " + _kahraman.Level(Ben), 14, Kagit, TextAnchor.MiddleCenter);
            Yazi(new Rect(183, 402, 152, 22), "Kaya   " + RockCount() + " / 4", 13, Kagit, TextAnchor.MiddleCenter);
        }

        private int RockCount()
        {
            int count = 0;
            foreach (var item in Esyam.Slots) if (item != null && item.Id.StartsWith("kaya-", StringComparison.Ordinal)) count++;
            return count;
        }
    }
}
