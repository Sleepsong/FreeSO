using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace FSO.Vitaboy
{
    /// <summary>
    /// The pixelation over a Sim that has nothing on, as the original game has it: which parts of the body are covered
    /// is up to the game's flags, and what is shown there is the Sim itself in big blocks.
    ///
    /// It takes three steps. Before the lot is drawn, Prepare draws the covered part of the Sim to a texture with one
    /// pixel for each block. While the lot is drawn, Begin comes before the Sim itself and Draw after it, which puts the
    /// blocks over the Sim.
    ///
    /// The blocks are flat and a Sim is not, so no single depth will do for them: far enough forward to cover all of the
    /// Sim, they show through a fridge the Sim stands behind. Instead the stencil buffer collects where they belong:
    /// wherever the middle of the covered part would be seen, and wherever any of the Sim is seen.
    /// </summary>
    public class AvatarCensor : IDisposable
    {
        private const int MaxBlocks = 64;     //across and down
        private const int Samples = 4;        //drawn across each block, and then averaged
        private const float BlockSize = 0.16f; //in the units of the Sim's skeleton (3 to a tile)
        private const float MinBlockPixels = 3;
        private const int FillPasses = 32;

        private struct CensorBox
        {
            public string Bone;
            public int Flag;
            public Vector3 Min;
            public Vector3 Max;

            public CensorBox(string bone, int flag, float x1, float y1, float z1, float x2, float y2, float z2)
            {
                Bone = bone;
                Flag = flag;
                //X is the other way round from the game's files, like in everything else loaded from them
                Min = new Vector3(-x2, y1, z1);
                Max = new Vector3(-x1, y2, z2);
            }
        }

        private const int ChestFlag = 2;

        //the extents of the boxes in the game's adult-censor and child-censor. Those for cats and dogs are the adult's.
        private static readonly CensorBox[] AdultBoxes = new CensorBox[]
        {
            new CensorBox("PELVIS", 1, -0.47f, -0.49f, -0.44f, 0.40f, 0.49f, 0.49f),
            new CensorBox("SPINE2", ChestFlag, -0.31f, -0.42f, -0.04f, 0.20f, 0.43f, 0.46f),
            new CensorBox("HEAD", 4, -0.29f, -0.36f, -0.44f, 0.76f, 0.34f, 0.53f),
            new CensorBox("L_HAND", 8, -0.02f, -0.20f, -0.13f, 0.63f, 0.18f, 0.12f),
            new CensorBox("R_HAND", 16, -0.03f, -0.19f, -0.13f, 0.62f, 0.18f, 0.12f),
            new CensorBox("L_FOOT", 32, -0.14f, -0.20f, -0.27f, 0.26f, 0.20f, 0.83f),
            new CensorBox("R_FOOT", 64, -0.14f, -0.20f, -0.27f, 0.26f, 0.20f, 0.83f),
        };

        private static readonly CensorBox[] ChildBoxes = new CensorBox[]
        {
            new CensorBox("PELVIS", 1, -0.41f, -0.39f, -0.34f, 0.33f, 0.37f, 0.36f),
            new CensorBox("SPINE2", ChestFlag, -0.39f, -0.36f, -0.25f, 0.27f, 0.34f, 0.31f),
            new CensorBox("HEAD", 4, -0.22f, -0.30f, -0.37f, 0.63f, 0.30f, 0.44f),
            new CensorBox("L_HAND", 8, -0.04f, -0.14f, -0.11f, 0.46f, 0.14f, 0.11f),
            new CensorBox("R_HAND", 16, -0.05f, -0.15f, -0.11f, 0.45f, 0.13f, 0.11f),
            new CensorBox("L_FOOT", 32, -0.06f, -0.16f, -0.18f, 0.24f, 0.14f, 0.62f),
            new CensorBox("R_FOOT", 64, -0.07f, -0.14f, -0.18f, 0.23f, 0.16f, 0.62f),
        };

        private const int FullBodyFlag = 1 << 7;

        private static RenderTarget2D Detail; //shared: only used within Prepare
        private static SpriteBatch Batch;
        private static AlphaTestEffect AlphaTest;

        private RenderTarget2D Blocks;
        private readonly List<Rectangle> Parts = new List<Rectangle>(); //in blocks: what each box covers
        private readonly List<float> PartDepths = new List<float>(); //of the middle of each
        private Point ViewSize;
        private Point Origin; //of the blocks on the screen
        private int BlockPixels;
        private float Depth; //of the nearest corner: for when there is no stencil buffer
        private bool Marking; //between Begin and Draw
        private DepthStencilState DepthBefore;

        /// <summary>Whether there is something to draw. Once only: the camera or the Sim may have moved by the next time.</summary>
        public bool Ready { get; private set; }

        /// <summary>
        /// Draws the covered parts of a Sim to the texture. Changes the render target, so not while anything else is being drawn.
        /// </summary>
        /// <param name="viewSize">The size, in pixels, of what the lot is going to be drawn to.</param>
        /// <param name="drawSim">Draws the Sim with the projection it is given.</param>
        public void Prepare(GraphicsDevice device, Skeleton skeleton, int flags, bool child, bool coverChest, Point viewSize,
            Matrix world, Matrix view, Matrix projection, Action<Matrix> drawSim)
        {
            Ready = false;
            if (skeleton == null || flags == 0 || viewSize.X <= 0 || viewSize.Y <= 0) return;

            var viewProjection = view * projection;
            var pixelsPerUnit = PixelsPerUnit(skeleton, world, view, projection, viewSize);
            if (pixelsPerUnit <= 0) return;
            BlockPixels = (int)Math.Round(Math.Max(MinBlockPixels, BlockSize * pixelsPerUnit));

            //where each box is on the screen
            var areas = new List<Rectangle>();
            PartDepths.Clear();
            var depth = 1f;
            var corners = new Vector3[8];
            foreach (var box in child ? ChildBoxes : AdultBoxes)
            {
                if ((flags & (box.Flag | FullBodyFlag)) == 0) continue;
                if (box.Flag == ChestFlag && !coverChest && (flags & FullBodyFlag) == 0) continue;
                var bone = skeleton.GetBone(box.Bone);
                if (bone == null) continue;
                new BoundingBox(box.Min, box.Max).GetCorners(corners);
                var toScreen = bone.AbsoluteMatrix * world * viewProjection;
                var min = new Vector2(float.MaxValue);
                var max = new Vector2(float.MinValue);
                var behind = false;
                foreach (var corner in corners)
                {
                    var pos = Vector4.Transform(new Vector4(corner, 1), toScreen);
                    if (pos.W <= 0.001f)
                    {
                        behind = true;
                        break;
                    }
                    var at = new Vector2((pos.X / pos.W + 1) * viewSize.X / 2, (1 - pos.Y / pos.W) * viewSize.Y / 2);
                    min = Vector2.Min(min, at);
                    max = Vector2.Max(max, at);
                    depth = Math.Min(depth, pos.Z / pos.W);
                }
                if (behind || max.X < 0 || max.Y < 0 || min.X > viewSize.X || min.Y > viewSize.Y) continue;
                areas.Add(new Rectangle((int)Math.Floor(min.X), (int)Math.Floor(min.Y),
                    (int)Math.Ceiling(max.X) - (int)Math.Floor(min.X), (int)Math.Ceiling(max.Y) - (int)Math.Floor(min.Y)));
                var middle = Vector4.Transform(new Vector4((box.Min + box.Max) / 2, 1), toScreen);
                PartDepths.Add(MathHelper.Clamp(middle.Z / middle.W, 0, 1));
            }
            if (areas.Count == 0) return;

            var all = areas[0];
            foreach (var area in areas) all = Rectangle.Union(all, area);
            //very close up, bigger blocks rather than a bigger texture
            BlockPixels = Math.Max(BlockPixels, (int)Math.Ceiling(Math.Max(all.Width, all.Height) / (float)(MaxBlocks - 1)));
            Origin = all.Location;
            ViewSize = viewSize;
            Depth = MathHelper.Clamp(depth, 0, 1);
            Parts.Clear();
            var size = Point.Zero;
            foreach (var area in areas)
            {
                var left = (area.Left - Origin.X) / BlockPixels;
                var top = (area.Top - Origin.Y) / BlockPixels;
                var right = Math.Min(MaxBlocks, (area.Right - Origin.X + BlockPixels - 1) / BlockPixels);
                var bottom = Math.Min(MaxBlocks, (area.Bottom - Origin.Y + BlockPixels - 1) / BlockPixels);
                Parts.Add(new Rectangle(left, top, right - left, bottom - top));
                size = new Point(Math.Max(size.X, right), Math.Max(size.Y, bottom));
            }

            if (Detail == null || Detail.IsDisposed || Detail.GraphicsDevice != device)
            {
                Detail = new RenderTarget2D(device, MaxBlocks * Samples, MaxBlocks * Samples, true, SurfaceFormat.Color, DepthFormat.Depth24);
                Batch?.Dispose();
                Batch = new SpriteBatch(device);
                AlphaTest?.Dispose();
                AlphaTest = new AlphaTestEffect(device) { VertexColorEnabled = true, AlphaFunction = CompareFunction.GreaterEqual, ReferenceAlpha = 128 };
            }
            if (Blocks == null || Blocks.IsDisposed || Blocks.GraphicsDevice != device)
            {
                Blocks = new RenderTarget2D(device, MaxBlocks, MaxBlocks, false, SurfaceFormat.Color, DepthFormat.None);
            }

            //the whole texture shows the part of the screen that starts at the first block
            var shown = MaxBlocks * BlockPixels;
            var scale = new Vector2(viewSize.X / (float)shown, viewSize.Y / (float)shown);
            var centre = new Vector2((Origin.X + shown / 2f) / viewSize.X * 2 - 1, 1 - (Origin.Y + shown / 2f) / viewSize.Y * 2);
            var crop = Matrix.CreateTranslation(-centre.X, -centre.Y, 0) * Matrix.CreateScale(scale.X, scale.Y, 1);

            device.SetRenderTarget(Detail);
            device.Clear(Color.Transparent);
            device.DepthStencilState = DepthStencilState.Default;
            device.BlendState = BlendState.AlphaBlend;
            drawSim(projection * crop);

            //average each block. The Sim only covers part of the ones along its edge: drawing them over themselves makes
            //those solid too, in the colour of the part that is covered.
            device.SetRenderTarget(Blocks);
            device.Clear(Color.Transparent);
            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            for (int i = 0; i < FillPasses; i++) Batch.Draw(Detail, new Rectangle(0, 0, MaxBlocks, MaxBlocks), Color.White);
            Batch.End();
            device.SetRenderTarget(null);
            Ready = true;
        }

        private static float PixelsPerUnit(Skeleton skeleton, Matrix world, Matrix view, Matrix projection, Point viewSize)
        {
            var pelvis = skeleton.GetBone("PELVIS");
            if (pelvis == null) return 0;
            var eye = Vector3.Transform(Vector3.Transform(pelvis.AbsolutePosition, world), view);
            var a = Vector4.Transform(new Vector4(eye, 1), projection);
            var b = Vector4.Transform(new Vector4(eye + new Vector3(0, 1, 0), 1), projection);
            if (a.W <= 0.001f || b.W <= 0.001f) return 0;
            return Math.Abs(b.Y / b.W - a.Y / a.W) * viewSize.Y / 2;
        }

        private static readonly BlendState NoColor = new BlendState() { ColorWriteChannels = ColorWriteChannels.None };

        //where this passes, 1 goes into the stencil buffer
        private static readonly DepthStencilState MarkMiddle = new DepthStencilState()
        {
            DepthBufferEnable = true,
            DepthBufferWriteEnable = false,
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 1
        };

        private static readonly DepthStencilState MarkSim = new DepthStencilState()
        {
            DepthBufferEnable = true,
            DepthBufferWriteEnable = true,
            StencilEnable = true,
            StencilFunction = CompareFunction.Always,
            StencilPass = StencilOperation.Replace,
            ReferenceStencil = 1
        };

        private static readonly DepthStencilState WhereMarked = new DepthStencilState()
        {
            DepthBufferEnable = true,
            DepthBufferWriteEnable = true,
            DepthBufferFunction = CompareFunction.Always,
            StencilEnable = true,
            StencilFunction = CompareFunction.Equal,
            StencilPass = StencilOperation.Keep,
            ReferenceStencil = 1
        };

        private static bool HasStencil(GraphicsDevice device)
        {
            var targets = device.GetRenderTargets();
            var format = (targets.Length > 0) ? (targets[0].RenderTarget as RenderTarget2D)?.DepthStencilFormat : device.PresentationParameters.DepthStencilFormat;
            return format == DepthFormat.Depth24Stencil8;
        }

        /// <summary>Comes right before the Sim is drawn. Leaves a depth state that the Sim has to be drawn with.</summary>
        public void Begin(GraphicsDevice device)
        {
            Marking = Ready && HasStencil(device);
            if (!Marking) return;
            DepthBefore = device.DepthStencilState;
            device.Clear(ClearOptions.Stencil, Color.Transparent, 1, 0);
            DrawParts(device, NoColor, MarkMiddle);
            device.DepthStencilState = MarkSim;
        }

        /// <summary>Draws the blocks over the Sim, right after it. Whatever is in front of the Sim hides them too.</summary>
        public void Draw(GraphicsDevice device)
        {
            if (!Ready) return;
            Ready = false;
            if (Marking) device.DepthStencilState = DepthBefore;
            DrawParts(device, BlendState.AlphaBlend, Marking ? WhereMarked : DepthStencilState.Default);
            Marking = false;
        }

        private void DrawParts(GraphicsDevice device, BlendState blend, DepthStencilState depth)
        {
            var viewport = device.Viewport;
            var scale = new Vector2(viewport.Width / (float)ViewSize.X, viewport.Height / (float)ViewSize.Y);

            //the sprite batch leaves its own render states behind
            var oldBlend = device.BlendState;
            var oldDepth = device.DepthStencilState;
            var oldRaster = device.RasterizerState;
            var oldSampler = device.SamplerStates[0];
            AlphaTest.Projection = Matrix.CreateOrthographicOffCenter(0, viewport.Width, viewport.Height, 0, 0, -1);
            Batch.Begin(SpriteSortMode.Immediate, blend, SamplerState.PointClamp, depth, RasterizerState.CullNone, AlphaTest);
            for (int i = 0; i < Parts.Count; i++)
            {
                var part = Parts[i];
                var at = new Vector2(Origin.X + part.X * BlockPixels, Origin.Y + part.Y * BlockPixels) * scale;
                Batch.Draw(Blocks, at, part, Color.White, 0, Vector2.Zero, scale * BlockPixels, SpriteEffects.None, Marking ? PartDepths[i] : Depth);
            }
            Batch.End();
            device.BlendState = oldBlend;
            device.DepthStencilState = oldDepth;
            device.RasterizerState = oldRaster;
            device.SamplerStates[0] = oldSampler;
        }

        public void Dispose()
        {
            Blocks?.Dispose();
            Blocks = null;
            Ready = false;
        }
    }
}
