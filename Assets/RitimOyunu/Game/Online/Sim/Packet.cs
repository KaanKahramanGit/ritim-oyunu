using System;

namespace RitimOyunu.Game.Online.Sim
{
    /// <summary>Bozuk ya da yarım gelmiş paket. Paket atılır, oyun durmaz.</summary>
    public sealed class PacketException : Exception
    {
        public PacketException(string message) : base(message) { }
    }

    /// <summary>Ağa yazılacak baytlar. Büyüdükçe yer açar, sonra yeniden kullanılır.</summary>
    public sealed class PacketWriter
    {
        public byte[] Data { get; private set; } = new byte[512];
        public int Length { get; private set; }

        public void Clear() => Length = 0;

        public void Byte(int value)
        {
            if (Length == Data.Length)
            {
                byte[] bigger = new byte[Data.Length * 2];
                Array.Copy(Data, bigger, Length);
                Data = bigger;
            }
            Data[Length++] = (byte)value;
        }

        public void Bool(bool value) => Byte(value ? 1 : 0);

        /// <summary>Sekiz evet-hayır tek baytta.</summary>
        public void Flags(bool a, bool b = false, bool c = false, bool d = false, bool e = false, bool f = false, bool g = false, bool h = false) =>
            Byte((a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0) | (e ? 16 : 0) | (f ? 32 : 0) | (g ? 64 : 0) | (h ? 128 : 0));

        /// <summary>Küçük sayılar az yer tutar; eksi de olabilir.</summary>
        public void Int(int value)
        {
            uint left = (uint)((value << 1) ^ (value >> 31));
            while (left >= 128) { Byte((int)(left & 127) | 128); left >>= 7; }
            Byte((int)left);
        }

        public void Float(double value)
        {
            int bits = BitConverter.SingleToInt32Bits((float)value);
            Byte(bits); Byte(bits >> 8); Byte(bits >> 16); Byte(bits >> 24);
        }

        /// <summary>Derece; 0,006 derece incelikte iki bayt.</summary>
        public void Angle(double degrees)
        {
            double turn = degrees / 360;
            int value = (int)Math.Round((turn - Math.Floor(turn)) * 65536) & 65535;
            Byte(value); Byte(value >> 8);
        }
    }

    public sealed class PacketReader
    {
        private byte[] _data = Array.Empty<byte>();
        private int _at, _end;

        public int Left => _end - _at;

        public void Open(byte[] data, int length)
        {
            _data = data ?? throw new ArgumentNullException(nameof(data));
            if (length < 0 || length > data.Length) throw new ArgumentOutOfRangeException(nameof(length));
            _at = 0; _end = length;
        }

        public int Byte()
        {
            if (_at >= _end) throw new PacketException("Paket yarım.");
            return _data[_at++];
        }

        public bool Bool() => Byte() != 0;

        public int Int()
        {
            uint value = 0;
            for (int shift = 0; shift < 35; shift += 7)
            {
                int part = Byte();
                value |= (uint)(part & 127) << shift;
                if ((part & 128) == 0) return (int)(value >> 1) ^ -(int)(value & 1);
            }
            throw new PacketException("Sayı çok uzun.");
        }

        public float Float()
        {
            int bits = Byte() | Byte() << 8 | Byte() << 16 | Byte() << 24;
            float value = BitConverter.Int32BitsToSingle(bits);
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new PacketException("Sayı değil.");
            return value;
        }

        public double Angle() => (Byte() | Byte() << 8) * 360.0 / 65536;

        /// <summary>Sınırı aşan bir uzunluk belleği şişirmesin.</summary>
        public int Count(int max)
        {
            int count = Int();
            if (count < 0 || count > max) throw new PacketException("Liste çok uzun: " + count);
            return count;
        }
    }
}
