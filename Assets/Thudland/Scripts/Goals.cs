// Thudland — goal mode: short challenges with a timer. GOAL picks the next one; finishing gives +25 XP, a star
// and confetti. Challenges: fling Thud high, hit the target with Thud, topple a domino line, knock down a foam
// tower, launch Thud far. A banner at the top shows the task and the time left; X cancels.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Vibeskill.Thudland
{
    public sealed class Goals : MonoBehaviour
    {
        public static Goals Instance { get; private set; }
        public Transform canvas;
        public System.Action<string> toast;
        public bool Running => running != null;
        public static int Stars { get => PlayerPrefs.GetInt("stars", 0); private set { PlayerPrefs.SetInt("stars", value); PlayerPrefs.Save(); } }

        Coroutine running;
        GameObject banner; Text bannerText;
        readonly List<Item> spawned = new List<Item>();
        int next;

        void Awake() { Instance = this; next = PlayerPrefs.GetInt("goal_next", 0); }

        static Vector3 HeroPos => Targets.Hero != null && Targets.Hero.pelvis != null ? Targets.Hero.pelvis.position : Vector3.zero;
        static Vector3 CamFwd { get { var f = Camera.main != null ? Camera.main.transform.forward : Vector3.forward; f.y = 0; return f.normalized; } }

        public void StartNext()
        {
            Stop(false);
            int kind = next % 5; next++; PlayerPrefs.SetInt("goal_next", next);
            running = StartCoroutine(kind switch { 0 => FlingHigh(), 1 => HitTarget(), 2 => Dominoes(), 3 => Tower(), _ => LaunchFar() });
        }

        public bool HasBanner => banner != null;
        public void Stop(bool cancelled)
        {
            if (running != null) StopCoroutine(running);
            running = null;
            if (banner != null) Destroy(banner);
            foreach (var it in spawned) if (it != null) it.Despawn();
            spawned.Clear();
            if (cancelled) toast?.Invoke("Goal cancelled");
        }

        void Banner(string text)
        {
            if (banner != null) Destroy(banner);
            var root = UiKit.Rect("GoalBanner", canvas, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(960, 116));
            banner = root.gameObject;
            var card = UiKit.Panel(root, UiKit.Hex("#FFFFFF"), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero); card.raycastTarget = false;    // only its X is a control
            bannerText = UiKit.Label(card.transform, text, UiKit.UiBlack, 40, UiKit.Navy, Vector2.zero, Vector2.one, new Vector2(-40, 0), new Vector2(-120, 0));
            var x = UiKit.Rect("X", card.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-56, 0), new Vector2(84, 84));
            var xi = x.gameObject.AddComponent<Image>(); xi.sprite = UiKit.Fill; xi.type = Image.Type.Sliced; xi.color = UiKit.Orange; xi.raycastPadding = Vector4.one * -22f;
            UiKit.Label(x, "X", UiKit.Display, 36, UiKit.Navy, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            x.gameObject.AddComponent<Button>().onClick.AddListener(() => Stop(true));
        }

        IEnumerator Timed(string task, float seconds, System.Func<bool> done)
        {
            float t = seconds;
            while (t > 0f)
            {
                if (bannerText != null) bannerText.text = $"{task}   {Mathf.CeilToInt(t)}s";
                if (done()) { Win(task); yield break; }
                t -= Time.deltaTime;
                yield return null;
            }
            toast?.Invoke("Time's up! Tap GOAL to try another");
            Stop(false);
        }

        void Win(string task)
        {
            Stars = Stars + 1;
            Progress.AddXp(25f);
            var cam = Camera.main;
            if (cam != null) { Fx.Confetti(cam.transform.position + cam.transform.forward * 5f + Vector3.up, Vector3.up, 140); }
            Fx.PlayUi("chime"); Fx.Play("confetti", HeroPos, 0.9f);
            toast?.Invoke($"GOAL! ★ {Stars}");
            running = null;
            StartCoroutine(CleanupLater());
        }

        IEnumerator CleanupLater()
        {
            if (banner != null) Destroy(banner);
            yield return new WaitForSeconds(3f);
            foreach (var it in spawned) if (it != null) it.Despawn();
            spawned.Clear();
        }

        Item Spawn(string id, Vector3 p, Quaternion r) { var it = Item.Spawn(id, p, r); if (it != null) spawned.Add(it); return it; }

        // ---------------- challenges ----------------
        IEnumerator FlingHigh()
        {
            const float goal = 8f;
            Banner("Fling Thud 8 m high!");
            yield return Timed("Fling Thud 8 m high!", 40f, () => HeroPos.y >= goal);
        }

        IEnumerator LaunchFar()
        {
            Vector3 start = HeroPos; start.y = 0;
            Banner("Launch Thud 14 m away!");
            yield return Timed("Launch Thud 14 m away!", 40f, () => { var p = HeroPos; p.y = 0; return (p - start).magnitude >= 14f; });
        }

        IEnumerator HitTarget()
        {
            Vector3 p = Targets.Clamp(HeroPos + CamFwd * 9f + Vector3.Cross(Vector3.up, CamFwd) * Random.Range(-4f, 4f)); p.y = 0.02f;
            var target = Spawn("target_board", p, Quaternion.LookRotation(-CamFwd));
            Banner("Hit the target with Thud!");
            bool hit = false;
            var hero = Targets.Hero;
            var heroCols = hero != null ? hero.GetComponentsInChildren<Collider>() : new Collider[0];
            yield return Timed("Hit the target with Thud!", 45f, () =>
            {
                if (target == null) return hit;
                var tb = target.GetComponentInChildren<Renderer>().bounds; tb.Expand(0.25f);
                foreach (var c in heroCols) if (c != null && tb.Intersects(c.bounds)) { hit = true; break; }
                return hit;
            });
        }

        IEnumerator Dominoes()
        {
            Vector3 c = Targets.Clamp(HeroPos + CamFwd * 6f); c.y = 0.02f;
            Vector3 side = Vector3.Cross(Vector3.up, CamFwd);
            var row = new List<Item>();
            for (int i = 0; i < 10; i++)
            {
                var it = Spawn("domino", c - side * 2.8f + side * i * 0.62f, Quaternion.LookRotation(side));
                if (it != null) row.Add(it);
            }
            Banner("Topple all 10 dominoes!");
            yield return Timed("Topple all 10 dominoes!", 45f, () =>
            {
                foreach (var d in row) if (d != null && Vector3.Dot(d.transform.up, Vector3.up) > 0.7f) return false;
                return true;
            });
        }

        IEnumerator Tower()
        {
            Vector3 c = Targets.Clamp(HeroPos + CamFwd * 6f); c.y = 0.05f;
            var blocks = new List<Item>();
            for (int level = 0; level < 4; level++)
                for (int i = 0; i < 3 - level % 2; i++)
                {
                    float off = (i - (2 - level % 2) * 0.5f) * 0.62f;
                    var it = Spawn("foam_block", c + Vector3.Cross(Vector3.up, CamFwd) * off + Vector3.up * level * 0.61f, Quaternion.LookRotation(CamFwd));
                    if (it != null) blocks.Add(it);
                }
            yield return new WaitForSeconds(0.5f);
            Banner("Knock down the foam tower!");
            yield return Timed("Knock down the foam tower!", 45f, () =>
            {
                foreach (var b in blocks) if (b != null && b.transform.position.y > 0.9f) return false;
                return true;
            });
        }
    }
}
