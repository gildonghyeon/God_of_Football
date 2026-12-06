using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace MyFootballCareer
{
    // 실시간 대전: 두 기기의 계산이 아주 조금이라도 달라지면(기기마다 실수 계산이 미세하게 다를 수 있음)
    // 초대한 쪽 엔진의 상태를 통째로 받아 그대로 덮어써서 다시 같은 경기로 만듦
    public partial class MatchReplayEngine
    {
        static readonly Dictionary<Type, FieldInfo[]> stateFields = new Dictionary<Type, FieldInfo[]>();

        // 옮길 칸: 이름 순서로 (기기마다 같은 순서)
        static FieldInfo[] StateFields(Type t)
        {
            if (stateFields.TryGetValue(t, out var fs)) return fs;
            var list = new List<FieldInfo>();
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                if (Carried(f.FieldType)) list.Add(f);
            list.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            fs = list.ToArray();
            stateFields[t] = fs;
            return fs;
        }

        // 경기 중 바뀌는 값만 (화면 연결·포메이션 설정 같은 것은 두 기기가 처음부터 같음)
        static bool Carried(Type t)
        {
            if (t == typeof(float) || t == typeof(int) || t == typeof(bool) || t == typeof(double) || t == typeof(long) || t == typeof(string) || t.IsEnum) return true;
            if (t == typeof(float[]) || t == typeof(int[]) || t == typeof(bool[])) return true;
            if (t == typeof(List<float>) || t == typeof(List<int>)) return true;
            if (t == typeof(ReplayDot[]) || t == typeof(ReplayEvent) || IsRandom(t)) return true;
            return false;
        }
        static bool IsRandom(Type t) { return t.FullName != null && t.FullName.StartsWith("System.Random"); }

        public byte[] SaveState()
        {
            var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms)) { WriteObj(w, this); w.Write(0x51A7E); }
            return ms.ToArray();
        }

        public bool LoadState(byte[] data)
        {
            try
            {
                using (var r = new BinaryReader(new MemoryStream(data)))
                {
                    ReadObj(r, this);
                    if (r.ReadInt32() != 0x51A7E) throw new InvalidDataException("끝 표시가 다름");
                }
                return true;
            }
            catch (Exception e) { Debug.LogWarning("경기 상태를 옮기지 못함: " + e.Message); return false; }
        }

        void WriteObj(BinaryWriter w, object o)
        {
            foreach (var f in StateFields(o.GetType())) WriteVal(w, f.FieldType, f.GetValue(o));
        }

        void ReadObj(BinaryReader r, object o)
        {
            foreach (var f in StateFields(o.GetType()))
            {
                object cur = f.GetValue(o);
                object v = ReadVal(r, f.FieldType, cur);
                if (!ReferenceEquals(v, cur) || f.FieldType.IsValueType) f.SetValue(o, v);
            }
        }

        void WriteVal(BinaryWriter w, Type t, object v)
        {
            if (t == typeof(float)) w.Write(BitConverter.SingleToInt32Bits((float)v));
            else if (t == typeof(int)) w.Write((int)v);
            else if (t == typeof(bool)) w.Write((bool)v);
            else if (t == typeof(double)) w.Write(BitConverter.DoubleToInt64Bits((double)v));
            else if (t == typeof(long)) w.Write((long)v);
            else if (t.IsEnum) w.Write(Convert.ToInt32(v));
            else if (t == typeof(string)) { w.Write(v != null); if (v != null) w.Write((string)v); }
            else if (t == typeof(float[])) { var a = (float[])v; w.Write(a == null ? -1 : a.Length); if (a != null) foreach (var x in a) w.Write(BitConverter.SingleToInt32Bits(x)); }
            else if (t == typeof(int[])) { var a = (int[])v; w.Write(a == null ? -1 : a.Length); if (a != null) foreach (var x in a) w.Write(x); }
            else if (t == typeof(bool[])) { var a = (bool[])v; w.Write(a == null ? -1 : a.Length); if (a != null) foreach (var x in a) w.Write(x); }
            else if (t == typeof(List<float>)) { var a = (List<float>)v; w.Write(a == null ? -1 : a.Count); if (a != null) foreach (var x in a) w.Write(BitConverter.SingleToInt32Bits(x)); }
            else if (t == typeof(List<int>)) { var a = (List<int>)v; w.Write(a == null ? -1 : a.Count); if (a != null) foreach (var x in a) w.Write(x); }
            else if (t == typeof(ReplayDot[]))
            {
                var a = (ReplayDot[])v; w.Write(a == null ? -1 : a.Length);
                if (a != null) foreach (var d in a) WriteObj(w, d);   // 포메이션 자리(def)는 경기 내내 같음
            }
            else { w.Write(v != null); if (v != null) WriteObj(w, v); }   // 사건·난수 생성기
        }

        object ReadVal(BinaryReader r, Type t, object cur)
        {
            if (t == typeof(float)) return BitConverter.Int32BitsToSingle(r.ReadInt32());
            if (t == typeof(int)) return r.ReadInt32();
            if (t == typeof(bool)) return r.ReadBoolean();
            if (t == typeof(double)) return BitConverter.Int64BitsToDouble(r.ReadInt64());
            if (t == typeof(long)) return r.ReadInt64();
            if (t.IsEnum) return Enum.ToObject(t, r.ReadInt32());
            if (t == typeof(string)) return r.ReadBoolean() ? r.ReadString() : null;
            if (t == typeof(float[]))
            {
                int n = r.ReadInt32(); if (n < 0) return null;
                var a = cur is float[] c && c.Length == n ? c : new float[n];
                for (int i = 0; i < n; i++) a[i] = BitConverter.Int32BitsToSingle(r.ReadInt32());
                return a;
            }
            if (t == typeof(int[]))
            {
                int n = r.ReadInt32(); if (n < 0) return null;
                var a = cur is int[] c && c.Length == n ? c : new int[n];
                for (int i = 0; i < n; i++) a[i] = r.ReadInt32();
                return a;
            }
            if (t == typeof(bool[]))
            {
                int n = r.ReadInt32(); if (n < 0) return null;
                var a = cur is bool[] c && c.Length == n ? c : new bool[n];
                for (int i = 0; i < n; i++) a[i] = r.ReadBoolean();
                return a;
            }
            if (t == typeof(List<float>))
            {
                int n = r.ReadInt32(); if (n < 0) return null;
                var a = cur as List<float> ?? new List<float>(); a.Clear();
                for (int i = 0; i < n; i++) a.Add(BitConverter.Int32BitsToSingle(r.ReadInt32()));
                return a;
            }
            if (t == typeof(List<int>))
            {
                int n = r.ReadInt32(); if (n < 0) return null;
                var a = cur as List<int> ?? new List<int>(); a.Clear();
                for (int i = 0; i < n; i++) a.Add(r.ReadInt32());
                return a;
            }
            if (t == typeof(ReplayDot[]))
            {
                int n = r.ReadInt32(); if (n < 0) return cur;
                var a = (ReplayDot[])cur;
                if (a == null || a.Length != n) throw new InvalidDataException("선수 수가 다름");
                foreach (var d in a) ReadObj(r, d);
                return a;
            }
            if (!r.ReadBoolean()) return IsRandom(t) ? cur : null;   // 난수 생성기는 늘 있음
            object o = cur ?? (t == typeof(ReplayEvent) ? new ReplayEvent() : null);
            if (o == null) throw new InvalidDataException(t.Name + "을(를) 만들 수 없음");
            ReadObj(r, o);
            return o;
        }
    }
}
