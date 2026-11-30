using System.Collections;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Monocle;

namespace Celeste.Mod.XaphanHelper.Enemies
{
    [Tracked(true)]
    [CustomEntity("XaphanHelper/RotateFireflea")]
    public class RotateFireflea : RotateEnemy
    {
        private Wiggler scaleWiggler;

        private Sprite Body;

        private Sprite Bodylast;

        public VertexLight Light;

        private bool PlayerBounced;

        private Coroutine StopRoutine = new();

        private int MaxBounces;

        private int Bounced;

        private int Group;

        public EntityID eid;

        public RotateFireflea(EntityData data, Vector2 offset, EntityID eid) : base(data, offset)
        {
            this.eid = eid;
            Group = data.Int("group", -1);
            Collider = new Hitbox(8f, 8f, -4f, -4f);
            pc.Collider = new Hitbox(8f, 8f, -4f, -4f);
            bc.Collider = new Circle(8f);
            Add(new PlayerCollider(OnBounce, new Hitbox(12f, 3f, -6f, -4f)));
            MaxBounces = data.Int("maxBounces", 0);
            HitSound = "event:/game/xaphan/fireflea_hit";
            Health = 20;
            Body = new Sprite(GFX.Game, "enemies/Xaphan/Fireflea/");
            Body.AddLoop("body", "body", 0.04f);
            Body.Play("body");
            Body.CenterOrigin();
            sprites.Add(Body);
            Bodylast = new Sprite(GFX.Game, "enemies/Xaphan/Fireflea/");
            Bodylast.AddLoop("bodyLast", "bodyLast", 0.04f);
            Bodylast.Play("bodyLast");
            Bodylast.CenterOrigin();
            if (MaxBounces == 1)
            {
                Bodylast.SetAnimationFrame(Body.CurrentAnimationFrame);
                SetSpriteAlpha(Bodylast, 1f);
            }
            else
            {
                SetSpriteAlpha(Bodylast, 0f);
            }
            sprites.Add(Bodylast);
            foreach (Sprite sprite in sprites)
            {
                Add(sprite);
            }
            Add(Light = new VertexLight(Vector2.Zero, Color.White, 1f, 24, 32));
            Add(scaleWiggler = Wiggler.Create(0.5f, 4f, delegate (float f)
            {
                Body.Scale = Vector2.One * (1f + f * 0.3f);
            }));
        }

        public override void Update()
        {
            base.Update();
            if (Group != -1)
            {
                foreach (RotateFireflea fireflea in SceneAs<Level>().Tracker.GetEntities<RotateFireflea>())
                {
                    if (fireflea.Group == Group && fireflea != this)
                    {
                        fireflea.Moving = Moving;
                    }
                }
            }
        }

        public override void onHitPlayer(Player player)
        {
            if (player.Bottom >= Y - 4f && player.Speed.Y <= 0f)
            {
                player.Die(new Vector2(0f, -1f));
            }
        }

        protected override void OnSquish(CollisionData data)
        {

        }

        private void OnBounce(Player player)
        {
            if (player.Bottom < Y + 1 && player.Speed.Y >= 0f && !Freezed && !PlayerBounced)
            {
                PlayerBounced = true;
                Add(new Coroutine(Bounce(player)));
            }
        }

        private IEnumerator Bounce(Player player)
        {
            if (player.Scene == null || player.Dead)
            {
                PlayerBounced = false;
                yield break;
            }
            scaleWiggler.Start();
            XaphanModule.refillJumps = false;
            player.Bounce((int)(Y - 4f));
            Bounced++;
            if (Bounced == MaxBounces && MaxBounces > 0)
            {
                Die();
            }
            else
            {
                Audio.Play(HitSound, Center);
                if (Bounced == MaxBounces - 1 && MaxBounces > 0)
                {
                    Add(new Coroutine(FadeToLast(0.35f)));
                }
            }
            if (StopRoutine.Active)
            {
                StopRoutine.Cancel();
            }
            Add(StopRoutine = new Coroutine(Stop()));
            yield return 0.05f;
            PlayerBounced = false;
        }

        private IEnumerator Stop()
        {
            Moving = false;
            yield return 0.35f;
            Moving = true;
        }

        private IEnumerator FadeToLast(float duration)
        {
            Bodylast.SetAnimationFrame(Body.CurrentAnimationFrame);
            for (float i = 0f; i < 1f; i += Engine.DeltaTime / duration)
            {
                float eased = Ease.Linear(i);
                SetSpriteAlpha(Bodylast, eased);
                yield return null;
            }
            SetSpriteAlpha(Bodylast, 1f);
        }
    }
}
