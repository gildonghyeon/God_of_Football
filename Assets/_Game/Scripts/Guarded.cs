using System;
namespace MyFootballCareer
{
    // 메모리 변조 막기: 돈·노력 포인트·능력치처럼 중요한 값을 메모리에 그대로 두지 않습니다.
    // 값은 쓸 때마다 새 난수로 가려 두고(숫자 검색으로 찾기 어렵게) 검사값을 함께 둡니다. 누가 메모리를 직접 고치면 읽을 때 검사값이 맞지 않아 들킵니다.
    public static class GuardState
    {
        // 변조를 발견함. 켜지면 저장을 멈추고, 게임은 마지막 저장을 다시 읽습니다 (CareerBootstrap)
        public static bool Tripped { get; private set; }
        public static void Trip() { Tripped = true; }
        public static void Clear() { Tripped = false; }

        static ulong state = Seed();
        static ulong Seed()
        {
            var b = Guid.NewGuid().ToByteArray();
            ulong s = BitConverter.ToUInt64(b, 0) ^ BitConverter.ToUInt64(b, 8);
            return s == 0 ? 0x9E3779B97F4A7C15UL : s;
        }
        // 0이 아닌 난수 (xorshift)
        internal static ulong Next()
        {
            state ^= state << 13; state ^= state >> 7; state ^= state << 17;
            return state;
        }
        internal static ulong Mix(ulong v, ulong key)
        {
            unchecked
            {
                ulong x = (v + 0x9E3779B97F4A7C15UL) * 0xBF58476D1CE4E5B9UL ^ key;
                x ^= x >> 29; x *= 0x94D049BB133111EBUL; x ^= x >> 32;
                return x;
            }
        }
    }

    public struct GuardedLong
    {
        ulong masked, check, key;   // key가 0이면 아직 쓰지 않은 값 (0)
        public long Value
        {
            get
            {
                if (key == 0)
                {
                    if (masked != 0 || check != 0) GuardState.Trip();
                    return 0;
                }
                ulong v = masked ^ key;
                if (check != GuardState.Mix(v, key)) { GuardState.Trip(); return 0; }
                return unchecked((long)v);
            }
            set
            {
                key = GuardState.Next();
                ulong v = unchecked((ulong)value);
                masked = v ^ key;
                check = GuardState.Mix(v, key);
            }
        }
    }

    public struct GuardedFloat
    {
        GuardedLong bits;
        public float Value
        {
            get { return BitConverter.ToSingle(BitConverter.GetBytes(unchecked((int)bits.Value)), 0); }
            set { bits.Value = BitConverter.ToInt32(BitConverter.GetBytes(value), 0); }
        }
    }

    public struct GuardedInt
    {
        GuardedLong bits;
        public int Value { get { return unchecked((int)bits.Value); } set { bits.Value = value; } }
    }
}
