using Game.Core;
using UnityEngine;

namespace Game.Gameplay.Combat
{
    public sealed class CombatAudio
    {
        internal enum Cue
        {
            Swing, Hit, Critical, Spin, SlamWindup, SlamImpact, MonsterAttack,
            MonsterHurt, MonsterDeath, PlayerHurt, PlayerDown, Count
        }

        private readonly IAudioService _audio;
        private readonly LocalPlayerAnchor _listener;
        private readonly AudioClip[] _clips;
        private readonly AudioHandle[] _playing = new AudioHandle[24];
        private readonly float[] _next = new float[2 * (int)Cue.Count];
        private readonly int[] _variant = new int[(int)Cue.Count];
        private uint _seed = 937;
        private int _cursor;
        private float _combatUntil, _bossUntil;
        public bool InCombat => Time.unscaledTime < _combatUntil;
        public bool InBossFight => Time.unscaledTime < _bossUntil;

        internal void ReportThreat(Vector3 position, bool boss)
        {
            var target = _listener.Target;
            float radius = boss ? 36f : 22f;
            if (!target || (position - target.position).sqrMagnitude > radius * radius) return;
            if (boss) _bossUntil = Time.unscaledTime + 3f;
            else _combatUntil = Time.unscaledTime + 3f;
        }

        public CombatAudio(IAudioService audio, LocalPlayerAnchor listener, AudioClip[] clips)
        {
            _audio = audio;
            _listener = listener;
            _clips = clips;
        }

        internal void Play(Cue cue, Vector3 position, bool local = false)
        {
            var target = _listener.Target;
            if (!target || _clips == null || (position - target.position).sqrMagnitude > 32f * 32f) return;
            int kind = (int)cue;
            int gate = local ? kind : kind + (int)Cue.Count;
            float now = Time.unscaledTime;
            if (now < _next[gate]) return;
            _next[gate] = now + (cue == Cue.MonsterHurt ? .12f : .065f);

            // 独立随机序列，避开上一条，音频不影响战斗掷点。
            _seed = unchecked(_seed * 1664525u + 1013904223u);
            int variant = (_variant[kind] + 1 + (int)(_seed >> 31)) % 3;
            _variant[kind] = variant;
            int index = kind * 3 + variant;
            if (index >= _clips.Length) return;
            float gain = cue switch
            {
                Cue.MonsterHurt => .39f,
                Cue.SlamWindup or Cue.Swing => .53f,
                Cue.Hit or Cue.MonsterAttack => .62f,
                Cue.Critical or Cue.SlamImpact or Cue.PlayerDown => .88f,
                _ => .72f
            };
            _playing[_cursor] = _audio.Play(_clips[index], AudioBus.Combat, gain,
                position: position, spatialBlend: local ? .22f : 1f, minDistance: 3f,
                maxDistance: 32f, pitch: .97f + ((_seed >> 16) & 255) * (.06f / 255f));
            _cursor = (_cursor + 1) % _playing.Length;
        }

        public void StopAll()
        {
            _combatUntil = _bossUntil = 0;
            for (int i = 0; i < _playing.Length; i++) _audio.Stop(_playing[i]);
            System.Array.Clear(_next, 0, _next.Length);
        }
    }
}
