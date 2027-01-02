using System;

namespace RitimOyunu.Game.Yaratik.Sim
{
    public enum AttackShape
    {
        /// <summary>Önündeki dilime vurur.</summary>
        Swing,
        /// <summary>Çevresindeki daireye vurur.</summary>
        Slam,
        /// <summary>Oyuncuların olduğu yere, birkaç daireye birden.</summary>
        Rain,
        /// <summary>Çizdiği şerit boyunca koşar, değdiğine vurur.</summary>
        Charge
    }

    /// <summary>Yaratığın bir saldırısı. Süreler saniye, uzunluklar harita birimidir; hepsi başlangıç değeridir.</summary>
    [Serializable]
    public sealed class CreatureAttack
    {
        public string Name = "";
        public AttackShape Shape;
        /// <summary>Yetenek bloklanamaz ve sendeletir; düz vuruş bloklanır.</summary>
        public bool IsSkill;
        /// <summary>Oyuncu gövdeden bu kadar uzaktayken başlatılır.</summary>
        public float MinRange, MaxRange = 3;
        /// <summary>Dilimin ve dairenin yarıçapı, şeridin yarı eni.</summary>
        public float Radius = 2.5f;
        /// <summary>Dilimin açısı, derece.</summary>
        public float Arc = 100;
        /// <summary>Şeridin boyu ve koşunun hızı.</summary>
        public float Length, Speed;
        /// <summary>Uyarının göründüğü andan darbeye kadar.</summary>
        public float Windup = 0.6f;
        public float Damage = 5, Cooldown = 1.5f;
        /// <summary>Saldırıdan sonra durduğu süre: karşılık verme fırsatı.</summary>
        public float Rest = 0.5f;
        /// <summary>Kaç daire düşer, ne kadar dağılır, aralarında kaç saniye vardır.</summary>
        public int Count = 1;
        public float Spread, Gap;
        public AttackElement Element;
        /// <summary>0 değilse yerde bu kadar saniye kalır ve içindekine Beat saniyede bir değer.</summary>
        public float Lasts, Beat;
        /// <summary>Değdiğini bu kadar saniye üşütüp yavaşlatır.</summary>
        public float Chill;
    }

    /// <summary>Bir türün dövüşü: hızı ve saldırıları. Hızı 0 olan yerinden ayrılmaz.</summary>
    [Serializable]
    public sealed class CreatureArms
    {
        public float Speed;
        /// <summary>Sondaki önce denenir: düz vuruş başta durur.</summary>
        public CreatureAttack[] Attacks = Array.Empty<CreatureAttack>();
    }

    /// <summary>Yerde görünen tehlike: HitTick gelince içinde kalan hasar yer. Dolması, ne zaman vuracağını gösterir.</summary>
    public sealed class DangerZone
    {
        public int Id { get; internal set; }
        public Creature Creature { get; internal set; }
        public CreatureAttack Attack { get; internal set; }
        public AttackShape Shape => Attack.Shape;
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float DirX { get; internal set; }
        public float DirY { get; internal set; }
        /// <summary>Gövde payı dahil yarıçap.</summary>
        public float Radius { get; internal set; }
        public long StartTick { get; internal set; }
        public long HitTick { get; internal set; }
    }

    /// <summary>Yaratığın darbesi oyuncuya değdi. Blok, dash ve hasar hesabı dövüş kurallarınındır.</summary>
    public readonly struct CreatureBlow
    {
        public readonly Creature Creature;
        public readonly CreatureAttack Attack;
        public readonly int Target;
        /// <summary>Darbenin geldiği yer.</summary>
        public readonly float X, Y;
        public CreatureBlow(Creature creature, CreatureAttack attack, int target, float x, float y) { Creature = creature; Attack = attack; Target = target; X = x; Y = y; }
    }
}
