namespace RitimOyunu.Game.Combat.Sim
{
    /// <summary>Silahın değdiği hedef. Yaratıkları harita doldurur.</summary>
    public struct HitTarget
    {
        /// <summary>Dövüşçüde numarası, yaratıkta ~Id.</summary>
        public int Id;
        public double X, Z;
        public double Facing;
        public bool IsSlowed;
        public bool IsWindingUp;
        /// <summary>Yavaşlamış, sendelemiş ya da kırılmış.</summary>
        public bool IsWeak;
        /// <summary>Üstündeki zehrin kalan hasarı.</summary>
        public double Poison;
    }

    /// <summary>Bir isabetin sonucu. Hasar, hedefin zırhından öncedir.</summary>
    public struct WeaponTouch
    {
        public double Damage;
        public double StaminaDamage;
        /// <summary>0 ise saldırının kendi sendeletmesi geçerlidir.</summary>
        public double Stagger;
        public double Push;
        public double Sleep;
        public double DashLock;
        public double Charm;
        public bool ClearsPoison;
        public bool Steals;
        public bool Tethers;
        /// <summary>Hedefe süren etki; yoksa null.</summary>
        public AbilityEffect Effect;
        public DamageElement Element;
        /// <summary>Sökülen ok ya da iğne sayısı.</summary>
        public int Popped;
    }
}
