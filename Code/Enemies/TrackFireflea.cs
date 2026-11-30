using System;
using System.Collections;
using Celeste.Mod.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Monocle;

namespace Celeste.Mod.XaphanHelper.Enemies
{
    [Tracked(true)]
    [CustomEntity("XaphanHelper/TrackFireflea")]
    public class TrackFireflea : TrackEnemy
    {
        private Wiggler scaleWiggler;

        private MTexture lineSprite;

        private Sprite Body;

        private Sprite Bodylast;

        private Sprite Outline;

        public VertexLight Light;

        private bool PlayerBounced;

        private bool MoveAfterBounce;

        private bool DieOnBounceAtLastNode;

        private bool ForcePause;

        private Coroutine StopRoutine = new();

        private int MaxBounces;

        private int Bounced;

        private int Group;

        private float timer = 0f;

        private float alpha = 0f;

        private float outlineAlpha = 0f;

        public EntityID eid;

        public TrackFireflea(EntityData data, Vector2 offset, EntityID eid) : base(data, offset)
        {
            this.eid = eid;
            Group = data.Int("group", -1);
            Collider = new Hitbox(8f, 8f, -4f, -4f);
            pc.Collider = new Hitbox(8f, 8f, -4f, -4f);
            bc.Collider = new Circle(8f);
            Add(new PlayerCollider(OnBounce, new Hitbox(12f, 3f, -6f, -4f)));
            MoveAfterBounce = data.Bool("moveAfterBounce", false);
            DieOnBounceAtLastNode = data.Bool("dieOnBounceAtLastNode", false);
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
            Outline = new Sprite(GFX.Game, "enemies/Xaphan/Fireflea/");
            Outline.AddLoop("outline", "outline", 0f);
            Outline.Play("outline");
            Outline.CenterOrigin();
            Add(Outline);
            lineSprite = GFX.Game["util/XaphanHelper/line"];
            foreach (Sprite sprite in sprites)
            {
                Add(sprite);
            }
            Add(Light = new VertexLight(Vector2.Zero, Color.White, 1f, 24, 32));
            Add(scaleWiggler = Wiggler.Create(0.5f, 4f, delegate (float f)
            {
                Body.Scale = Vector2.One * (1f + f * 0.3f);
            }));
            timer = Calc.Random.NextFloat();
        }

        public override void Update()
        {
            base.Update();
            alpha = Calc.Approach(alpha, 0.5f * (0.5f + ((float)Math.Sin(timer) + 1f) * 0.5f), Engine.DeltaTime / 2);
            outlineAlpha = Calc.Approach(outlineAlpha, 0.75f, Engine.DeltaTime);
            Outline.Position = (Up ? End : Start) - Position;
            Outline.Color = Color.White * outlineAlpha;
            Outline.Visible = MoveAfterBounce && (Position != (Up ? End : Start) && !(DieOnBounceAtLastNode && !Up));
            if (MoveAfterBounce && ForcePause)
            {
                WaitTime = 1f;
                PauseTimer = 1f;
            }
            if (Group != -1)
            {
                foreach (TrackFireflea fireflea in SceneAs<Level>().Tracker.GetEntities<TrackFireflea>())
                {
                    if (fireflea.Group == Group && fireflea != this)
                    {
                        fireflea.Moving = Moving;
                    }
                }
            }
            timer += Engine.DeltaTime * 4f;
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
            if (MoveAfterBounce)
            {
                PauseTimer = 0f;
                ForcePause = false;
            }
            if ((DieOnBounceAtLastNode && !Up) || (Bounced == MaxBounces && MaxBounces > 0))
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
            if (Percent > 0 && Percent < 1)
            {
                Moving = false;
                yield return 0.35f;
                Moving = true;
            }
        }

        public override void OnTrackStart()
        {
            if (MoveAfterBounce)
            {
                ForcePause = true;
            }
        }

        public override void OnTrackEnd()
        {
            alpha = outlineAlpha = 0f;
        }

        public override void OnTrackNode()
        {
            alpha = outlineAlpha = 0f;
        }

        public override void OnLastNode()
        {
            if (DieOnBounceAtLastNode)
            {
                Add(new Coroutine(FadeToLast(0.35f)));
            }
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

        public override void Render()
        {
            if (MoveAfterBounce && !(DieOnBounceAtLastNode && !Up))
            {
                Draw.SineTextureH(lineSprite, Up ? End : Start, Vector2.Zero, new Vector2(Vector2.Distance(Position, Up ? End : Start) / 128f, 1.5f), Calc.Angle(Position, Up ? End : Start) + (float)Math.PI, Color.Gray * alpha, SpriteEffects.None, timer, 1f, 1, 0.08f);
            }
            base.Render();
        }
    }
}
