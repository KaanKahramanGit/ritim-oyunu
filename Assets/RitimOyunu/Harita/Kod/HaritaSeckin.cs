using System.Collections.Generic;
using RitimOyunu.Game.Combat.Sim;
using RitimOyunu.Game.Yaratik.Sim;
using UnityEngine;

namespace RitimOyunu.Harita
{
    /// <summary>
    /// Seçkin yaratıkların haritadaki yüzü: bölgenin elementinden mod havuzu, adı, ayağının altındaki halka, yerde bıraktığı izler ve
    /// patlamalar. Kurallar Game/Yaratik/Sim/CreatureSim.Elite.cs içindedir.
    /// </summary>
    public sealed partial class HaritaOyun
    {
        private static readonly (CreatureMods Mod, string Ad, Color Renk)[] SeckinMod =
        {
            (CreatureMods.FrostTrail, "Buz İzi", new Color(.55f, .84f, 1)), (CreatureMods.Brittle, "Kırılgan", new Color(.78f, .93f, 1)),
            (CreatureMods.StormCaller, "Fırtına Çağıran", new Color(.72f, .62f, 1)), (CreatureMods.Shielded, "Kalkanlı", new Color(.52f, .56f, 1)),
            (CreatureMods.FireTrail, "Alev İzi", new Color(1, .55f, .2f)), (CreatureMods.Molten, "Erimiş", new Color(1, .36f, .14f)),
            (CreatureMods.SoulEater, "Ruh Yiyen", new Color(.42f, .9f, .62f)), (CreatureMods.Bloodthirsty, "Kan Emen", new Color(.92f, .25f, .32f))
        };

        private int[] _modElement; // bölge numarasından element; yaratıklar bölgelerden önce kurulur
        private CreatureMods BolgeModlari(float x, float y)
        {
            _modElement ??= JsonUtility.FromJson<YapiDosya>(Resources.Load<TextAsset>("Harita/YapiVeri").text).elementler;
            int b = _v.Bolge(x, y); if (b < 0 || b >= _modElement.Length) return CreatureMods.None;
            Vector4 pay = ElementPay[_modElement[b]]; CreatureMods m = CreatureMods.None;
            if (pay.x > .3f) m |= CreatureMods.FrostTrail | CreatureMods.Brittle;
            if (pay.y > .3f) m |= CreatureMods.StormCaller | CreatureMods.Shielded;
            if (pay.z > .3f) m |= CreatureMods.FireTrail | CreatureMods.Molten;
            if (pay.w > .3f) m |= CreatureMods.SoulEater | CreatureMods.Bloodthirsty;
            return m;
        }

        private static string SeckinYazi(CreatureMods mods)
        {
            string s = ""; foreach (var m in SeckinMod) if ((mods & m.Mod) != 0) s += (s.Length > 0 ? " · " : "") + m.Ad;
            return s;
        }

        private static Color SeckinRenk(CreatureMods mods)
        {
            foreach (var m in SeckinMod) if ((mods & m.Mod) != 0) return m.Renk;
            return Kagit;
        }

        /// <summary>Pusudaki ya da uyuyan seçkin ele verilmez.</summary>
        private static bool SeckinGorunur(Creature c) => c.Mods != CreatureMods.None && c.IsSolid && c.Mood != Mood.Pile && c.Mood != Mood.Frozen;

        /// <summary>Ayağının altında, modlarının renginde dönen halka.</summary>
        private void SeckinHalka(IzAgi E, Yaratik m)
        {
            int n = CreatureSim.ModCount(m.C.Mods), i = 0; float r = Mathf.Max(1.1f, m.Govde * 1.5f) + .06f * Mathf.Sin(_t * 4 + m.C.Id) + m.C.Souls * .08f, dilim = Mathf.PI * 2 / n;
            YerDaire(E, m.gx, m.gy, 0, r, Alfa(SeckinRenk(m.C.Mods), .12f));
            foreach (var mod in SeckinMod)
            {
                if ((m.C.Mods & mod.Mod) == 0) continue;
                float q = _t * .8f + i++ * dilim; YerSerit(E, m.gx, m.gy, r - .18f, r, q, q + dilim * .88f, Alfa(mod.Renk, .85f), 24);
            }
        }

        private static Color ElementRenk(AttackElement e) => e == AttackElement.Fire ? new Color(1, .42f, .12f) : e == AttackElement.Cold ? new Color(.55f, .84f, 1) : e == AttackElement.Lightning ? new Color(.66f, .56f, 1) : Isaret;

        /// <summary>Yerde kalan iz; süresi biterken solar.</summary>
        private void IzLekesi(IzAgi E, DangerZone z, float simdi)
        {
            float g = Mathf.Clamp01((simdi - z.HitTick) / (z.Attack.Lasts * 60)), a = Mathf.Clamp01((1 - g) * 3); if (a <= 0) return;
            Color r = ElementRenk(z.Attack.Element); float nab = .85f + .15f * Mathf.Sin(_t * 9 + z.Id);
            YerDaire(E, z.X, z.Y, 0, z.Radius, Alfa(r, .26f * a)); YerDaire(E, z.X, z.Y, 0, z.Radius * .6f * nab, Alfa(r, .30f * a)); YerDaire(E, z.X, z.Y, z.Radius - .12f, z.Radius, Alfa(r, .7f * a));
        }

        /// <summary>Mod saldırısının indiği an.</summary>
        private void SeckinIndi(DangerZone z, float ses)
        {
            if (z.Attack.Lasts > 0) return;
            switch (z.Attack.Element)
            {
                case AttackElement.Lightning: _simsek.Add(new Simsek { X = z.X, Y = z.Y, Bas = _t - 1, Vur = _t, Tohum = z.Id * 37 % 9999 }); Cal(_sesKirik, ses); break;
                case AttackElement.Cold: IzOynat(Iz.Buz, z.X, z.Y, z.Radius * .5f, z.Radius, 1.2f, Ak, z.X); FilmOynat(Film.Buz, z.X, z.Y, z.Radius, .6f, Ak); Cal(_sesKirik, ses); break;
                default: IzOynat(Iz.Yanik, z.X, z.Y, z.Radius * .6f, z.Radius, 2, Ak, z.X); FilmOynat(Film.Patlama, z.X, z.Y, z.Radius * 1.1f, .6f, Ak); Cal(_sesDarbe, ses); break;
            }
        }

        // ------------------------------------------------------------------ deneme alanının düğmesi
        private int _denemeMod; // 0 kapalı, sonra SeckinMod sırası, en sonda hepsi
        private void SeckinDugme(Rect r)
        {
            string ad = _yar.TrialMods == CreatureMods.None ? "kapalı" : CreatureSim.ModCount(_yar.TrialMods) > 1 ? "hepsi" : SeckinYazi(_yar.TrialMods);
            if (Dugme(r, "Seçkin: " + ad, _yar.TrialMods != CreatureMods.None, 12)) SeckinSec((_denemeMod + 1) % (SeckinMod.Length + 2));
        }

        private void SeckinSec(int i)
        {
            _denemeMod = i; CreatureMods m = CreatureMods.None;
            if (i > SeckinMod.Length) foreach (var s in SeckinMod) m |= s.Mod; else if (i > 0) m = SeckinMod[i - 1].Mod;
            _yar.SetTrialMods(m);
        }
    }
}
