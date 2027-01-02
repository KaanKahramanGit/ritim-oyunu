using System;
using System.Collections.Generic;

namespace RitimOyunu.Game.Online.Sim
{
    /// <summary>
    /// Oda sahibinde, bir misafirin girdileri. Her paket alınmamış bütün tikleri taşır; burada yinelenenler atılır, sıra
    /// korunur. Kesintide biriken tikler hızlıca yetişir, hiçbir basış kaybolmaz.
    /// </summary>
    public sealed class InputQueue
    {
        private const int StartAt = 2, Calm = 4, MaxPerTick = 12, MaxWaiting = 600;

        private readonly Queue<InputFrame> _waiting = new Queue<InputFrame>();
        private int _next = -1;
        private bool _flowing;

        /// <summary>İşlenmiş son tik, misafirin saatinde; henüz yoksa -1.</summary>
        public int Ack { get; private set; } = -1;
        public int Waiting => _waiting.Count;

        public void Add(IReadOnlyList<InputFrame> frames)
        {
            foreach (InputFrame f in frames)
            {
                if (_next < 0) _next = f.Tick;
                if (f.Tick != _next || _waiting.Count >= MaxWaiting) continue; // eskisi geldi; arada boşluk varsa kalanı sonraki paketle gelir
                _waiting.Enqueue(f);
                _next++;
            }
        }

        /// <summary>Bu tikte işlenecekler. Çoğu zaman bir tane; az birikmişse boş, çok birikmişse birkaç tane.</summary>
        public void Take(List<InputFrame> result)
        {
            result.Clear();
            if (_waiting.Count == 0) _flowing = false;
            else if (_waiting.Count >= StartAt) _flowing = true;
            if (!_flowing) return;
            int count = _waiting.Count <= Calm ? 1 : Math.Min(MaxPerTick, 1 + (_waiting.Count - Calm + 3) / 4);
            for (int i = 0; i < count; i++) result.Add(_waiting.Dequeue());
            Ack = result[result.Count - 1].Tick;
        }
    }

    /// <summary>Misafirde: oda sahibinin henüz işlemediği tikler. Hem yinelemek hem de yeniden oynatmak için.</summary>
    public sealed class InputHistory
    {
        private readonly List<InputFrame> _frames = new List<InputFrame>();

        public IReadOnlyList<InputFrame> Pending => _frames;
        public IReadOnlyList<int> ConfirmedGear { get; private set; }

        public void Add(InputFrame frame)
        {
            if (_frames.Count > 0 && frame.Tick != _frames[_frames.Count - 1].Tick + 1) throw new ArgumentException("Tikler ardışık olmalı.", nameof(frame));
            _frames.Add(frame);
        }

        /// <summary>Bu tik ve öncesi işlenmiş.</summary>
        public void Confirm(int ack)
        {
            int done = 0;
            while (done < _frames.Count && _frames[done].Tick <= ack) done++;
            if (done > 0) ConfirmedGear = _frames[done - 1].Gear;
            _frames.RemoveRange(0, done);
        }
    }

    /// <summary>Oda sahibinde olanların listesi. Bir olay, bütün misafirler aldığını bildirene kadar durur.</summary>
    public sealed class NoteLog
    {
        private const int Keep = 400;
        private readonly List<Note> _notes = new List<Note>();
        private int _last;

        public int Last => _last;

        public void Add(int tick, NoteKind kind, int what, int a, int b = 0, float x = 0, float y = 0)
        {
            if (_notes.Count >= Keep) _notes.RemoveAt(0); // yanıt vermeyen biri belleği şişirmesin
            _notes.Add(new Note { Number = ++_last, Tick = tick, Kind = kind, What = what, A = a, B = b, X = x, Y = y });
        }

        public void CopyAfter(int number, List<Note> result, int max)
        {
            result.Clear();
            foreach (Note n in _notes)
                if (n.Number > number && result.Count < max) result.Add(n);
        }

        /// <summary>Herkesin aldıklarını siler.</summary>
        public void Forget(int number) => _notes.RemoveAll(n => n.Number <= number);
    }

    /// <summary>
    /// Misafirde ötekilerin görüntüsü: durumlar biraz bekletilir ve oda sahibinin saatiyle akıtılır. Böylece paketler
    /// düzensiz gelse de herkes düzgün yürür.
    /// </summary>
    public sealed class SnapshotBuffer
    {
        private const double MaxDrift = 0.08, Lost = 45;
        private readonly List<Snapshot> _waiting = new List<Snapshot>();
        private int _newest = -1;

        /// <summary>Gösterilen an, oda sahibinin saatinde.</summary>
        public double View { get; private set; } = -1;
        /// <summary>Gösterilen an bunun üstünden geçti; daha hiç gelmediyse null.</summary>
        public Snapshot Now { get; private set; }
        /// <summary>Sıradaki; arası bununla yumuşatılır.</summary>
        public Snapshot Next => _waiting.Count > 0 ? _waiting[0] : null;
        /// <summary>Now ile Next arasında neredeyiz, 0-1.</summary>
        public double Between => Now == null || Next == null ? 0 : Math.Max(0, Math.Min(1, (View - Now.Tick) / (Next.Tick - Now.Tick)));

        /// <summary>Yinelenen ya da geç kalan durum alınmaz.</summary>
        public bool Add(Snapshot s)
        {
            if (s.Tick <= _newest) return false;
            _newest = s.Tick;
            _waiting.Add(s);
            return true;
        }

        /// <summary>Misafirin her tikinde bir kez. passed: bu tikte üstünden geçilenler, eskiden yeniye.</summary>
        public void Advance(List<Snapshot> passed)
        {
            passed.Clear();
            if (_newest < 0) return;
            double wanted = _newest - OnlineRules.ViewDelay, gap = wanted - (View + 1);
            if (View < 0 || Math.Abs(gap) > Lost) View = wanted;
            else View += 1 + Math.Max(-MaxDrift, Math.Min(MaxDrift, gap * 0.02));
            while (_waiting.Count > 0 && (_waiting[0].Tick <= View || Now == null))
            {
                Now = _waiting[0];
                _waiting.RemoveAt(0);
                passed.Add(Now);
            }
        }
    }
}
