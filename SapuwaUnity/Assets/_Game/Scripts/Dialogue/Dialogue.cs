using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sapuwa
{
    /// anyone who can take part in a talk
    public interface IActor
    {
        void SayBegin(DialogueLine line);
        void SayMouth(float jaw, float wide, float narrow);
        void SayEnd();
        void ShowLook(string look);
    }

    /// <summary>
    /// Plays talks. Words, voice and performance come from GameData by the id of the line; no code names a sound file.
    /// Only one voice at a time. Who may speak is decided by the rank of the talk (Data/dialogue, "rules"):
    /// story &gt; mission &gt; interaction &gt; ambient. A higher rank ends a lower one that is only said on the way; the others wait
    /// their turn, or stay silent if their moment has passed.
    /// </summary>
    public class Dialogue : MonoBehaviour
    {
        const float Pause = 0.32f;                    // between two lines

        class Waiting { public Rank rank; }

        public event Action<string, string> LineStarted;      // who, text; both empty at the end
        public event Action<ChoiceDef> Asked;                  // answers to choose from; null = the choice is made
        public event Action<string> Answered;                  // the talk an answer leads to
        public AudioSource voice;
        public bool Running { get; private set; }
        public bool Casual { get; private set; }      // said on the way: the game goes on, a tap does not skip it
        public string LastTalk { get; private set; }
        public string Speaker { get; private set; } = "";
        /// small talk that makes room at once when somebody has something to say; set it after Play
        public bool Soft { get; set; }
        /// a new talk would be heard
        public bool Free => !Running || Soft;
        public Rank Rank { get; private set; }
        /// the answers on the screen, null while nobody has to choose
        public ChoiceDef Question { get; private set; }
        /// the talk that the last answer led to, "" if there was no choice
        public string Chosen { get; private set; } = "";

        readonly Dictionary<string, IActor> _actors = new();
        readonly Dictionary<string, float> _heard = new();     // when a talk ended
        readonly List<Waiting> _queue = new();
        bool _skip, _short;
        int _answer;

        public void Join(string who, IActor actor) => _actors[who] = actor;

        // --- who may speak --------------------------------------------------------------------------

        bool GivesWay(Rank to) => Running && (Soft || Casual && Rank < to);

        /// ends what is only said on the way and is less important than this talk; for everything else it waits
        public async Awaitable Room(string talk)
        {
            var rank = Game.I.data.Talk(talk).rank;
            while (Running) { if (GivesWay(rank)) Cut(); await Async.Frame(); }
        }

        void Cut() => _short = _skip = true;

        bool MyTurn(Waiting me)
        {
            if (Running) return false;
            foreach (var w in _queue) if (w == me) return true; else if (w.rank >= me.rank) return false;
            return true;
        }

        /// Waits until the talk is over. "casual" = said on the way; such a talk can be left out: because it was heard a moment
        /// ago (cooldown) or because somebody else speaks for too long (patience). False = nobody heard it.
        public async Awaitable<bool> Play(string id, bool casual = false)
        {
            var talk = Game.I.data.Talk(id);
            if (casual && talk.cooldown > 0f && _heard.TryGetValue(id, out float at) && Time.time - at < talk.cooldown) return false;
            if (Running || _queue.Count > 0)
            {
                bool room = GivesWay(talk.rank);
                if (room) Cut();
                else if (casual && talk.patience <= 0f) return false;
                var me = new Waiting { rank = talk.rank };
                int k = _queue.FindIndex(w => w.rank < me.rank);        // the most important first, then whoever came first
                _queue.Insert(k < 0 ? _queue.Count : k, me);
                try
                {
                    for (float t = 0f; !MyTurn(me); t += Time.deltaTime)
                    {
                        if (casual && t > Mathf.Max(talk.patience, room ? 0.5f : 0f)) return false;
                        await Async.Frame();
                    }
                }
                finally { _queue.Remove(me); }
            }
            Running = true;
            Soft = _short = false;
            Casual = casual;
            Rank = talk.rank;
            LastTalk = id;
            Chosen = "";
            try { await Speak(talk); }
            finally
            {
                Running = false;
                Speaker = "";
                _heard[id] = Time.time;
                if (Question != null) { Question = null; Asked?.Invoke(null); }
                LineStarted?.Invoke("", "");
            }
            return true;
        }

        /// one version of the talk; an answer leads on to the next one
        async Awaitable Speak(Talk talk)
        {
            int n = talk.versions.Length;
            foreach (string id in talk.versions[n < 2 ? 0 : Turns.Version(talk.id, Save.Heard(talk.id), n)].lines)
            {
                if (_short) return;
                if (id[0] == '?') await Speak(Game.I.data.Talk(await Ask(Game.I.data.Choice(id[1..]))));
                else await Say(Game.I.data.Line(id));
            }
        }

        async Awaitable<string> Ask(ChoiceDef c)
        {
            _answer = -1;
            Speaker = "";
            Question = c;
            Asked?.Invoke(c);
            while (_answer < 0) await Async.Frame();
            Question = null;
            Asked?.Invoke(null);
            Chosen = c.options[_answer].then;
            Answered?.Invoke(Chosen);
            return Chosen;
        }

        public void Choose(int i) { if (Question != null && i >= 0 && i < Question.options.Length) _answer = i; }

        /// lets a running word end
        public async Awaitable Quiet() { while (Running) await Async.Frame(); }

        /// this line is the last one, whatever would come after it
        public void EndSoon() => _short = Running;

        /// a tap: on to the next line
        public void Next() => _skip = Running && Question == null;

        async Awaitable Say(DialogueLine line)
        {
            _actors.TryGetValue(line.who, out var actor);
            var tr = line.track;
            float length = tr.seconds;
            _skip = false;
            if (line.voice)
            {
                if (line.voice.loadState == AudioDataLoadState.Unloaded) line.voice.LoadAudioData();
                for (float w = 0; line.voice.loadState == AudioDataLoadState.Loading && w < 0.5f; w += Time.unscaledDeltaTime) await Async.Frame();
                voice.clip = line.voice;
                voice.volume = Levels.Of(Bus.Voice);
                voice.Play();
                length = Mathf.Max(length, line.voice.length);
            }
            if (length <= 0f) length = 1f + line.text.Length * 0.05f;      // a line without a voice stays readable
            Speaker = line.who;
            LineStarted?.Invoke(line.who, line.text);
            actor?.SayBegin(line);
            float t = 0f;
            int look = 0;
            while (t < length && !_skip)
            {
                if (actor != null && tr.Valid) Perform(line, t, ref look, actor);
                await Async.Frame();
                t += Time.deltaTime;
                // stay with the voice if the picture stuttered (not while frames are recorded at their own pace)
                if (voice.isPlaying && voice.clip == line.voice && Mathf.Abs(voice.time - t) > 0.12f && Time.timeScale > 0f && Time.timeScale < 1.01f && Time.captureDeltaTime == 0f) t = voice.time;
            }
            voice.Stop();
            actor?.SayEnd();
            if (line.voice) line.voice.UnloadAudioData();
            if (!_skip) await Async.Wait(Pause);
        }

        static void Perform(DialogueLine line, float t, ref int look, IActor actor)
        {
            line.track.MouthAt(t, out float jaw, out float wide, out float narrow);
            actor.SayMouth(jaw, wide, narrow);
            while (look < line.looks.Length && t >= line.LookFrom(look)) actor.ShowLook(line.looks[look++].look);
        }
    }

    /// <summary>Which version of a talk comes next: first in the order they were written, then shuffled, never the same twice running.</summary>
    public static class Turns
    {
        public static int Version(string talk, int heard, int count)
        {
            if (count < 2) return 0;
            int round = heard / count, last = -1;
            var order = new int[count];
            for (int r = 0; r <= round; r++)
            {
                for (int i = 0; i < count; i++) order[i] = i;
                if (r > 0)
                {
                    var dice = new System.Random(Seed(talk) + r);
                    for (int i = count - 1; i > 0; i--) { int k = dice.Next(i + 1); (order[i], order[k]) = (order[k], order[i]); }
                    if (order[0] == last) (order[0], order[1]) = (order[1], order[0]);
                }
                last = order[count - 1];
            }
            return order[heard % count];
        }

        /// string.GetHashCode is not the same on every phone
        static int Seed(string s) { int h = 17; unchecked { foreach (char c in s) h = h * 31 + c; } return h & 0xFFFFFF; }
    }
}
