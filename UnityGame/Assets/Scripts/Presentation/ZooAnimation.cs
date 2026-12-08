using System.Linq;
using UnityEngine;

namespace ZooRummel
{
    sealed class MotionPart
    {
        public readonly Transform Transform;
        public readonly Vector3 Position, Scale;
        public readonly Quaternion Rotation;
        public MotionPart(Transform part) { Transform = part; Position = part.localPosition; Scale = part.localScale; Rotation = part.localRotation; }
        public void Reset() { Transform.localPosition = Position; Transform.localRotation = Rotation; Transform.localScale = Scale; }
    }

    sealed class AnimalMotion
    {
        public int SpeciesIndex { get; }
        public int Slot { get; }
        public Transform Root => root;
        readonly Transform root;
        readonly Vector3 home, size;
        readonly MotionPart[] parts;
        readonly float seed, arrivedAt;
        readonly bool entering;
        string reaction = "";
        float reactedAt = -100;

        public AnimalMotion(Transform root, int speciesIndex, int slot, int seed, bool entering)
        {
            this.root = root; SpeciesIndex = speciesIndex; Slot = slot; this.seed = seed * 1.73f;
            home = root.localPosition; size = root.localScale; arrivedAt = Time.unscaledTime; this.entering = entering;
            parts = root.GetComponentsInChildren<Transform>().Where(p => p != root).Select(p => new MotionPart(p)).ToArray();
        }

        public void React(string action) { reaction = action; reactedAt = Time.unscaledTime; }

        public void Tick(bool feeding, bool ready, bool tired, bool reduced)
        {
            float t = Time.unscaledTime;
            foreach (var part in parts) part.Reset();
            if (reduced) { root.localPosition = home; root.localRotation = Quaternion.identity; root.localScale = size; return; }
            float elapsed = t - reactedAt;
            float response = Mathf.Clamp01(1 - elapsed / 2.2f);
            float idle = t * (tired ? .55f : 1.4f) + seed;
            bool eating = reaction == "feed" && response > 0 || feeding && Mathf.Sin(idle * .6f) > .3f;
            bool playing = response > 0 && (reaction == "care" || reaction == "train" || reaction == "collect");
            float hop = playing ? Mathf.Abs(Mathf.Sin(elapsed * 8)) * .2f * response : 0;
            float sniff = Mathf.Sin(idle * .45f) > .6f ? .05f : 0;
            root.localPosition = home + new Vector3(Mathf.Sin(idle * .3f) * .1f, hop, Mathf.Cos(idle * .25f) * .08f);
            root.localRotation = Quaternion.Euler(0, Mathf.Sin(idle * .4f) * 18, playing ? Mathf.Sin(elapsed * 7) * 5 * response : 0);
            float arrival = entering ? Mathf.Clamp01((t - arrivedAt) / .45f) : 1;
            float pop = Mathf.SmoothStep(0, 1, arrival);
            root.localScale = Vector3.Scale(size, new Vector3(.85f + .15f * pop, pop, .85f + .15f * pop));
            int leg = 0;
            foreach (var part in parts)
            {
                string name = part.Transform.name;
                if (name == "Körper" || name == "Runder Bauch")
                    part.Transform.localScale = Vector3.Scale(part.Scale, new Vector3(1, 1 + Mathf.Sin(idle * 1.8f) * .025f, 1));
                if (name == "Kopf" || name == "Auge" || name == "Ohr" || name == "Schnabel" || name == "Horn" || name == "Mähne" || name == "Schnauze")
                {
                    float nod = eating ? -28 + Mathf.Sin(idle * 5) * 8 : Mathf.Sin(idle * .7f) * 6;
                    if (reaction == "treat" && response > 0) nod *= .3f;
                    var pivot = new Vector3(.45f, .8f, 0);
                    var tilt = Quaternion.Euler(0, Mathf.Sin(idle * .5f) * 8, nod);
                    part.Transform.localPosition = pivot + tilt * (part.Position - pivot) + new Vector3(0, sniff, 0);
                    part.Transform.localRotation = tilt * part.Rotation;
                }
                if (name == "Ohr") part.Transform.localRotation *= Quaternion.Euler(Mathf.Sin(idle * 4 + part.Position.z * 5) * 10, 0, 0);
                if (name == "Bein") part.Transform.localRotation *= Quaternion.Euler(0, 0, Mathf.Sin(idle * 3 + leg++ * Mathf.PI) * (playing ? 18 : 4));
                if (name == "Flügel") part.Transform.localRotation *= Quaternion.Euler(Mathf.Sin(idle * (ready || playing ? 8 : 2)) * (ready || playing ? 30 : 8), 0, 0);
                if (name == "Rüssel") part.Transform.localRotation *= Quaternion.Euler(Mathf.Sin(idle) * 12, 0, Mathf.Sin(idle * 1.7f) * 14);
            }
        }
    }

    sealed class VisitorMotion
    {
        static readonly Vector3[] Route = { new Vector3(0, .12f, -11), new Vector3(0, .12f, -3), new Vector3(-7, .12f, -3), new Vector3(0, .12f, -3), new Vector3(7, .12f, -3), new Vector3(0, .12f, -3) };
        readonly Transform root;
        readonly MotionPart[] parts;
        readonly float seed, lane, speed;
        int next;
        float pauseUntil, cheerUntil;

        public VisitorMotion(Transform root, int index)
        {
            this.root = root; seed = index * .7f; lane = (index % 3 - 1) * .35f; speed = 1.1f + index % 4 * .12f;
            int segment = index % Route.Length; next = (segment + 1) % Route.Length;
            root.localPosition = Vector3.Lerp(Route[segment], Route[next], (index % 5) / 5f) + new Vector3(0, 0, lane);
            parts = root.GetComponentsInChildren<Transform>().Where(p => p != root).Select(p => new MotionPart(p)).ToArray();
        }
        public void Cheer() => cheerUntil = Time.unscaledTime + 1.6f;
        public void Tick(bool reduced)
        {
            foreach (var part in parts) part.Reset();
            if (reduced) return;
            float t = Time.unscaledTime;
            var target = Route[next] + new Vector3(0, 0, lane);
            var position = root.localPosition; position.y = .12f;
            bool walking = t >= pauseUntil;
            if (walking)
            {
                var direction = target - position;
                position = Vector3.MoveTowards(position, target, Time.unscaledDeltaTime * speed);
                if (direction.sqrMagnitude > .001f) root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.LookRotation(direction), 1 - Mathf.Exp(-8 * Time.unscaledDeltaTime));
                if ((position - target).sqrMagnitude < .01f)
                {
                    pauseUntil = t + (next == 2 || next == 4 ? 1.8f + seed % 2 : .1f);
                    next = (next + 1) % Route.Length;
                }
            }
            else root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.identity, Time.unscaledDeltaTime * 3);
            root.localPosition = position + new Vector3(0, walking ? Mathf.Abs(Mathf.Sin(t * 7 + seed)) * .025f : 0, 0);
            foreach (var part in parts)
            {
                if (part.Transform.name != "Arm" && part.Transform.name != "Bein") continue;
                float phase = (part.Position.x < 0 ? 0 : Mathf.PI) + (part.Transform.name == "Arm" ? Mathf.PI : 0);
                float swing = walking ? Mathf.Sin(t * 7 + seed + phase) * 22 : 0;
                if (part.Transform.name == "Arm" && t < cheerUntil) part.Transform.localRotation = part.Rotation * Quaternion.Euler(0, 0, (part.Position.x < 0 ? -1 : 1) * (110 + Mathf.Sin(t * 9) * 20));
                else part.Transform.localRotation = part.Rotation * Quaternion.Euler(swing, 0, 0);
            }
        }
    }
}
