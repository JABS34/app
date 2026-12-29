using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using UnityEngine.UI;

namespace UnityEngine
{
    /// <summary>Writes what the player would see: the interface as HTML and the 3D scene as data for Blender.</summary>
    public static class Export
    {
        private static readonly Dictionary<Texture2D, string> Saved = new Dictionary<Texture2D, string>();

        public static void Frame(string folder, string name)
        {
            Directory.CreateDirectory(folder);
            StringBuilder html = new StringBuilder();
            string font(string w) => new Uri(Path.Combine(SceneFile.Assets, "Resources/BERNEOX/Fonts/" + w + ".ttf")).AbsoluteUri;
            html.Append("<!DOCTYPE html><meta charset=utf-8><style>@font-face{font-family:B;font-weight:400;src:url(").Append(font("BarlowSemiCondensed-Regular"))
                .Append(")}@font-face{font-family:B;font-weight:600;src:url(").Append(font("BarlowSemiCondensed-SemiBold")).Append(")}@font-face{font-family:B;font-weight:900;src:url(").Append(font("LondrinaSolid-Black"))
                .Append(")}html,body{margin:0;background:#140f0b}#screen{position:relative;overflow:hidden;background-color:").Append(Camera.main is Camera lens ? Css(lens.backgroundColor) : "#140f0b").Append(";width:").Append(Screen.width).Append("px;height:").Append(Screen.height)
                .Append("px;background-size:100% 100%}#screen div{position:absolute;box-sizing:border-box}.t{display:flex;font-family:B;line-height:1.2}</style><div id=screen data-frame=").Append(name).Append('>');
            foreach (Canvas canvas in Canvas.Roots.OrderBy(c => c.sortingOrder))
            {
                RectTransform root = (RectTransform)canvas.transform;
                Vector2 size = root.Size;
                html.Append("<div style=\"left:0;bottom:0;transform-origin:0 100%;transform:scale(").Append(F(root.CanvasFactor)).Append(");width:").Append(F(size.x)).Append("px;height:").Append(F(size.y)).Append("px\">");
                foreach (Transform child in root.children) Element(html, (RectTransform)child, folder);
                html.Append("</div>");
            }
            File.WriteAllText(Path.Combine(folder, name + ".html"), html.Append("</div>").ToString());
            Scene(Path.Combine(folder, name + ".json"));
        }

        private static void Element(StringBuilder html, RectTransform at, string folder)
        {
            if (!at.gameObject.selfActive || at.TryGetComponent(out Canvas own) && !own.enabled) return;
            Rect r = at.InParent;
            StringBuilder style = new StringBuilder($"left:{F(r.x)}px;bottom:{F(r.y)}px;width:{F(Math.Max(0f, r.width))}px;height:{F(Math.Max(0f, r.height))}px;");
            float turn = at.localRotation.eulerAngles.z, scale = at.localScale.x, tall = at.localScale.y;
            if (Math.Abs(turn) > 0.01f || Math.Abs(scale - 1f) > 0.001f || Math.Abs(tall - 1f) > 0.001f) style.Append($"transform-origin:{F(at.pivot.x * 100f)}% {F(100f - at.pivot.y * 100f)}%;transform:rotate({F(-turn)}deg) scale({F(scale)},{F(tall)});");
            if (at.TryGetComponent(out CanvasGroup group)) style.Append($"opacity:{F(group.alpha)};");
            if (at.TryGetComponent(out RectMask2D _)) style.Append("overflow:hidden;");
            // The masks of the game are a circle, or a sheet with round corners.
            bool hidden = at.TryGetComponent(out Mask mask) && !mask.showMaskGraphic;
            if (mask is object) style.Append("overflow:hidden;border-radius:" + (at.TryGetComponent(out Image shape) && shape.sprite == BerneoxUi.Circle ? "50%;" : "20px;"));
            string content = string.Empty, kind = string.Empty;
            if (at.TryGetComponent(out Graphic graphic) && graphic.enabled && !hidden)
            {
                Color tint = graphic.color;
                Selectable owner = at.GetComponentInParent<Selectable>();
                if (owner is object && ReferenceEquals(owner.targetGraphic, graphic) && !owner.IsInteractable() && owner.transition == Selectable.Transition.ColorTint)
                {
                    Color off = owner.colors.disabledColor;
                    tint = new Color(tint.r * off.r, tint.g * off.g, tint.b * off.b, tint.a * off.a);
                }
                if (graphic is Image image) content = Picture(style, image, tint, folder);
                else if (graphic is RawImage raw) style.Append($"background:url({Save((Texture2D)raw.texture, folder)}) center/100% 100% no-repeat;");
                else if (graphic is Text text) { kind = " class=t"; content = Words(style, text, tint); }
                else content = graphic.mainTexture is Texture2D picture ? picture.path != null ? Window(graphic, at.rect, picture, tint) : Painted(graphic, at.rect, picture, folder) : graphic is CurtainCloth || graphic is UiSkeleton || graphic is PianoBoard || graphic is SkyDial ? Painted(graphic, at.rect, null, folder) : Shape(graphic, at.rect, tint);
            }
            string touch = at.TryGetComponent(out Button button) && button.IsInteractable() ? $" data-touch=1 data-reach={(at.TryGetComponent(out Graphic surface) ? -surface.raycastPadding.x : 0f):0}" : string.Empty;
            html.Append($"<div{kind}{touch} title=\"{Escape(at.name)}\" style=\"{style}\">{content}");
            foreach (Transform child in at.children) if (child is RectTransform next) Element(html, next, folder);
            html.Append("</div>");
        }

        /// <summary>A sliced panel is drawn apart, inside its element: what is cut out of it must not cut what it contains.</summary>
        private static string Picture(StringBuilder style, Image image, Color tint, string folder)
        {
            // Tinting a picture by blending ignores the alpha, so opacity carries it.
            if (tint.a <= 0f) return string.Empty;
            if (image.sprite is null) { style.Append($"background-color:{Css(tint)};"); return string.Empty; }
            // Drawings with their own light and shade are dyed before, as the graphics card does.
            bool shaded = image.sprite.texture.path != null && image.sprite.texture.name.StartsWith("hud_");
            string file = shaded ? Dyed(image.sprite.texture, tint, folder) : Save(image.sprite.texture, folder);
            if (image.type == Image.Type.Sliced && image.sprite.border.x > 0f)
            {
                float border = image.sprite.border.x;
                if (shaded) return Alone($"border-image:url({file}) {F(border)} fill / {F(border / image.pixelsPerUnitMultiplier)}px stretch;opacity:{F(tint.a)};");
                return $"<div style=\"left:0;top:0;width:100%;height:100%;background-color:{Css(tint)};-webkit-mask-box-image:url({file}) {F(border)} fill / {F(border / image.pixelsPerUnitMultiplier)}px stretch\"></div>";
            }
            string size = image.preserveAspect ? "contain" : "100% 100%", mask = $"url({file}) center/{size} no-repeat";
            if (image.type == Image.Type.Filled)
            {
                if (image.fillMethod == Image.FillMethod.Radial360) mask += $",conic-gradient(#000 {F(image.fillAmount * 360f)}deg,transparent 0);-webkit-mask-composite:source-in;mask-composite:intersect";
                else throw new NotSupportedException("Fill " + image.fillMethod);
            }
            if (shaded) return Alone($"background:url({file}) center/{size} no-repeat;opacity:{F(tint.a)};{(image.type == Image.Type.Filled ? $"-webkit-mask:{mask};" : string.Empty)}");
            return Alone($"background:url({file}) center/{size} no-repeat {Css(new Color(tint.r, tint.g, tint.b))};{(tint.a < 1f ? $"opacity:{F(tint.a)};" : string.Empty)}background-blend-mode:multiply;-webkit-mask:{mask};");
        }

        /// <summary>A layer of its own: what hangs from a picture is neither cut by its edge nor as clear as it is.</summary>
        private static string Alone(string style) => $"<div style=\"left:0;top:0;width:100%;height:100%;{style}\"></div>";

        private static string Words(StringBuilder style, Text text, Color tint)
        {
            int column = (int)text.alignment % 3, row = (int)text.alignment / 3;
            string[] flex = { "flex-start", "center", "flex-end" }, align = { "left", "center", "right" };
            style.Append($"font-size:{text.fontSize}px;font-weight:{(text.font && text.font.name.EndsWith("SemiBold") ? 600 : text.font && text.font.name.EndsWith("Black") ? 900 : 400)};color:{Css(tint)};justify-content:{flex[column]};align-items:{flex[row]};text-align:{align[column]};");
            style.Append(text.horizontalOverflow == HorizontalWrapMode.Overflow ? "white-space:pre;" : "white-space:pre-wrap;");
            if (text.TryGetComponent(out Outline outline))
            {
                float d = outline.effectDistance.x;
                string c = Css(outline.effectColor);
                style.Append($"text-shadow:{F(d)}px {F(d)}px {c},-{F(d)}px {F(d)}px {c},{F(d)}px -{F(d)}px {c},-{F(d)}px -{F(d)}px {c};");
            }
            return "<span>" + Escape(text.text) + "</span>";
        }

        private static string Shape(Graphic graphic, Rect area, Color tint)
        {
            VertexHelper mesh = graphic.Draw();
            StringBuilder svg = new StringBuilder($"<svg width=100% height=100% viewBox=\"{F(area.xMin)} {F(-area.yMax)} {F(area.width)} {F(area.height)}\" style=\"position:absolute;overflow:visible\"><path fill=\"{Css(tint)}\" stroke=\"{Css(tint)}\" stroke-width=.3 d=\"");
            for (int i = 0; i < mesh.Indices.Count; i += 3)
                for (int k = 0; k < 3; k++) { Vector3 p = mesh.Verts[mesh.Indices[i + k]].position; svg.Append(k == 0 ? "M" : "L").Append(F(p.x)).Append(' ').Append(F(-p.y)).Append(k == 2 ? "Z" : ""); }
            return svg.Append("\"/></svg>").ToString();
        }

        /// <summary>A mesh that uncovers part of a picture: the picture, cut by its triangles.</summary>
        private static string Window(Graphic graphic, Rect area, Texture2D picture, Color tint)
        {
            VertexHelper mesh = graphic.Draw();
            if (mesh.Indices.Count == 0) return string.Empty;
            string id = "cut" + ++pictures;
            StringBuilder path = new StringBuilder();
            for (int i = 0; i < mesh.Indices.Count; i += 3)
                for (int k = 0; k < 3; k++) { Vector3 p = mesh.Verts[mesh.Indices[i + k]].position; path.Append(k == 0 ? "M" : "L").Append(F(p.x)).Append(' ').Append(F(-p.y)).Append(k == 2 ? "Z" : ""); }
            string box = $"{F(area.xMin)} {F(-area.yMax)} {F(area.width)} {F(area.height)}";
            return $"<svg width=100% height=100% viewBox=\"{box}\" style=\"position:absolute;overflow:visible;opacity:{F(tint.a)}\"><mask id={id} maskUnits=userSpaceOnUse x=-3000 y=-3000 width=6000 height=6000><path fill=#fff stroke=#fff stroke-width=1.5 d=\"{path}\"/></mask><image mask=\"url(#{id})\" href=\"{new Uri(picture.path).AbsoluteUri}\" x={F(area.xMin)} y={F(-area.yMax)} width={F(area.width)} height={F(area.height)} preserveAspectRatio=none /></svg>";
        }

        private static int pictures;

        /// <summary>A mesh with the colours of its corners over a picture made by the game, painted triangle by triangle.</summary>
        private static string Painted(Graphic graphic, Rect area, Texture2D texture, string folder)
        {
            VertexHelper mesh = graphic.Draw();
            if (mesh.Indices.Count == 0) return string.Empty;
            // On its side, a page that is measured standing up has more than four thousand units across.
            float detail = area.width > 2600f ? 0.3f : area.width < 200f ? 3f : 0.5f, aside = Math.Max(1500f, area.width * 0.5f + 60f);
            // What is far outside of the screen is not worth painting.
            float left = Math.Max(mesh.Verts.Min(v => v.position.x), area.center.x - aside), right = Math.Min(mesh.Verts.Max(v => v.position.x), area.center.x + aside);
            float low = Math.Max(mesh.Verts.Min(v => v.position.y), area.center.y - 1800f), high = Math.Min(mesh.Verts.Max(v => v.position.y), area.center.y + 1800f);
            int w = (int)((right - left) * detail) + 2, h = (int)((high - low) * detail) + 2;
            if (w < 3 || h < 3) return string.Empty;
            float[] paint = new float[w * h * 4];
            for (int i = 0; i < mesh.Indices.Count; i += 3)
            {
                UIVertex a = mesh.Verts[mesh.Indices[i]], b = mesh.Verts[mesh.Indices[i + 1]], c = mesh.Verts[mesh.Indices[i + 2]];
                float ax = (a.position.x - left) * detail, ay = (a.position.y - low) * detail, bx = (b.position.x - left) * detail, by = (b.position.y - low) * detail, cx = (c.position.x - left) * detail, cy = (c.position.y - low) * detail;
                float twice = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay);
                if (Math.Abs(twice) < 1e-5f) continue;
                for (int y = Math.Max(0, (int)Math.Min(ay, Math.Min(by, cy))); y <= Math.Min(h - 1, (int)Math.Max(ay, Math.Max(by, cy))); y++)
                for (int x = Math.Max(0, (int)Math.Min(ax, Math.Min(bx, cx))); x <= Math.Min(w - 1, (int)Math.Max(ax, Math.Max(bx, cx))); x++)
                {
                    float px = x + 0.5f, py = y + 0.5f, v = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / twice, u = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / twice, t = 1f - u - v;
                    // Half open, so that a shared side is painted once.
                    if (v < 0f || u <= 0f || t <= 0f) continue;
                    Color light = texture is null ? Color.white : texture.GetPixelBilinear(a.uv0.x * t + b.uv0.x * v + c.uv0.x * u, a.uv0.y * t + b.uv0.y * v + c.uv0.y * u);
                    Color ca = a.color, cb = b.color, cc = c.color;
                    float alpha = light.a * (ca.a * t + cb.a * v + cc.a * u);
                    int at = ((h - 1 - y) * w + x) * 4;
                    float under = paint[at + 3] * (1f - alpha), whole = alpha + under;
                    if (whole <= 0f) continue;
                    paint[at] = ((ca.r * t + cb.r * v + cc.r * u) * light.r * alpha + paint[at] * under) / whole;
                    paint[at + 1] = ((ca.g * t + cb.g * v + cc.g * u) * light.g * alpha + paint[at + 1] * under) / whole;
                    paint[at + 2] = ((ca.b * t + cb.b * v + cc.b * u) * light.b * alpha + paint[at + 2] * under) / whole;
                    paint[at + 3] = whole;
                }
            }
            byte[] raw = new byte[(w * 4 + 1) * h];
            for (int y = 0, i = 0, k = 0; y < h; y++) { raw[i++] = 0; for (int x = 0; x < w * 4; x++) raw[i++] = (byte)(Mathf.Clamp01(paint[k++]) * 255f + 0.5f); }
            string file = "mesh_" + ++pictures + ".png";
            WritePng(Path.Combine(folder, file), w, h, raw);
            return $"<img src={file} style=\"position:absolute;left:{F(left - area.xMin)}px;bottom:{F(low - area.yMin)}px;width:{F(w / detail)}px;height:{F(h / detail)}px\">";
        }

        private static string Save(Texture2D texture, string folder)
        {
            if (texture.path != null) return new Uri(texture.path).AbsoluteUri;
            if (Saved.TryGetValue(texture, out string file) && File.Exists(Path.Combine(folder, file))) return file;
            file = "sprite_" + texture.name.Replace(" ", "_") + ".png";
            byte[] raw = new byte[(texture.width * 4 + 1) * texture.height];
            for (int y = 0, i = 0; y < texture.height; y++)
            {
                raw[i++] = 0;
                for (int x = 0; x < texture.width; x++) { Color32 c = texture.pixels[(texture.height - 1 - y) * texture.width + x]; raw[i++] = c.r; raw[i++] = c.g; raw[i++] = c.b; raw[i++] = c.a; }
            }
            WritePng(Path.Combine(folder, file), texture.width, texture.height, raw);
            return Saved[texture] = file;
        }
        /// <summary>A copy of a picture multiplied by a colour. The opacity stays out.</summary>
        private static string Dyed(Texture2D texture, Color tint, string folder)
        {
            if (tint.r >= 1f && tint.g >= 1f && tint.b >= 1f) return new Uri(texture.path).AbsoluteUri;
            Color32 dye = new Color(tint.r, tint.g, tint.b);
            string file = $"dyed_{texture.name}_{dye.r:x2}{dye.g:x2}{dye.b:x2}.png";
            if (File.Exists(Path.Combine(folder, file))) return file;
            byte[] raw = ReadPng(texture.path, out int width, out int height);
            for (int y = 0, i = 0; y < height; y++)
            {
                i++;
                for (int x = 0; x < width; x++, i += 4) { raw[i] = (byte)(raw[i] * dye.r / 255); raw[i + 1] = (byte)(raw[i + 1] * dye.g / 255); raw[i + 2] = (byte)(raw[i + 2] * dye.b / 255); }
            }
            WritePng(Path.Combine(folder, file), width, height, raw);
            return file;
        }
        /// <summary>Rows of four bytes for each pixel, with a zero before every row. Only for the drawings of art/icons.</summary>
        private static byte[] ReadPng(string path, out int width, out int height)
        {
            byte[] all = File.ReadAllBytes(path);
            int Number(int at) => all[at] << 24 | all[at + 1] << 16 | all[at + 2] << 8 | all[at + 3];
            width = Number(16);
            height = Number(20);
            if (all[24] != 8 || all[25] != 6 || all[28] != 0) throw new NotSupportedException(path + " is not a plain PNG with alpha");
            using MemoryStream packed = new MemoryStream();
            for (int at = 8; at < all.Length; at += Number(at) + 12) if (all[at + 4] == 'I' && all[at + 5] == 'D') packed.Write(all, at + 8, Number(at));
            packed.Position = 0;
            int row = width * 4 + 1;
            byte[] raw = new byte[row * height];
            using (ZLibStream zip = new ZLibStream(packed, CompressionMode.Decompress)) zip.ReadExactly(raw);
            for (int y = 0; y < height; y++)
            {
                int start = y * row, filter = raw[start];
                for (int x = 1; x < row; x++)
                {
                    int left = x > 4 ? raw[start + x - 4] : 0, up = y > 0 ? raw[start + x - row] : 0, corner = x > 4 && y > 0 ? raw[start + x - row - 4] : 0;
                    int guess = left + up - corner, a = Math.Abs(guess - left), b = Math.Abs(guess - up), c = Math.Abs(guess - corner);
                    raw[start + x] += (byte)(filter == 1 ? left : filter == 2 ? up : filter == 3 ? (left + up) / 2 : filter == 4 ? a <= b && a <= c ? left : b <= c ? up : corner : 0);
                }
                raw[start] = 0;
            }
            return raw;
        }
        /// <param name="raw">Rows of four bytes for each pixel, with a zero before every row.</param>
        private static void WritePng(string path, int width, int height, byte[] raw)
        {
            using FileStream stream = File.Create(path);
            stream.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
            byte[] header = new byte[13];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header, width);
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
            header[8] = 8; header[9] = 6;
            Chunk(stream, "IHDR", header);
            using MemoryStream packed = new MemoryStream();
            using (ZLibStream zip = new ZLibStream(packed, CompressionLevel.Fastest, true)) zip.Write(raw);
            Chunk(stream, "IDAT", packed.ToArray());
            Chunk(stream, "IEND", new byte[0]);
        }
        private static void Chunk(Stream stream, string type, byte[] data)
        {
            byte[] body = Encoding.ASCII.GetBytes(type).Concat(data).ToArray(), number = new byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            stream.Write(number);
            stream.Write(body);
            uint crc = 0xffffffff;
            foreach (byte b in body) { crc ^= b; for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320 ^ (crc >> 1) : crc >> 1; }
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(number, ~crc);
            stream.Write(number);
        }

        // ---- 3D -----------------------------------------------------------------------------

        private static void Scene(string path)
        {
            Camera camera = Camera.main;
            List<object> meshes = new List<object>(), models = new List<object>(), lights = new List<object>();
            Dictionary<Mesh, string> shapes = new Dictionary<Mesh, string>();
            Dictionary<string, object> shapeData = new Dictionary<string, object>();
            foreach (GameObject o in World.Objects)
            {
                if (!o.activeInHierarchy) continue;
                if (o.TryGetComponent(out Light light) && light.enabled)
                    lights.Add(new { type = light.type.ToString(), color = C(light.color), light.intensity, light.range, position = V(light.transform.position), forward = V(light.transform.forward) });
                if (!o.TryGetComponent(out Renderer renderer) || !renderer.enabled) continue;
                Material m = renderer.sharedMaterial;
                object material = m is null ? null : new { onlyShadow = renderer.shadowCastingMode == Rendering.ShadowCastingMode.ShadowsOnly, sunlit = m.values.TryGetValue("_Shadowed", out object shadowed) && System.Convert.ToSingle(shadowed) < 0.5f, m.name, color = C(m.color), emission = C(m.emission), m.texture, m.tiling, dye = m.name == "Dyed" ? C((Color)m.values["_Dye"]) : null, glow = m.values.TryGetValue("_GlowStrength", out object shine) ? shine : 0f, flash = C(renderer.block?.GetValueOrDefault("_Flash") ?? Color.clear), values = m.name == "Water" ? Values(m) : null };
                if (renderer.model != null)
                {
                    Transform grip = o.transform.parent;
                    Animation body = o.GetComponent<Animation>();
                    models.Add(new
                    {
                        renderer.model, matrix = M(o.transform), material,
                        // The steps, a gesture of the whole body over them and another one from the waist up.
                        moves = body is null ? new object[0] : new[] { body.MainState, body.UnderState, body.GestureState }.Where(s => s is object)
                            .Select(s => (object)new { clip = s.clip.name.Substring(s.clip.name.LastIndexOf('|') + 1), s.time, loops = s.wrapMode != WrapMode.Once && s.wrapMode != WrapMode.ClampForever, s.upper }).ToArray(),
                        missing = o.transform.children.Where(b => b.localScale.x < 0.01f).Select(b => b.name).ToArray(),
                        heldBy = grip is object && grip.name.StartsWith("Grip") ? M(grip.parent) : null, hand = grip is object ? grip.name : null
                    });
                    continue;
                }
                Mesh shape = o.GetComponent<MeshFilter>()?.sharedMesh;
                if (!shape) continue;
                if (shape.model != null && shape.parts == null)
                {
                    models.Add(new { shape.model, matrix = M(o.transform), material, moves = new object[0], missing = new string[0], heldBy = (float[])null, hand = (string)null });
                    continue;
                }
                string key = shape.kind?.ToString();
                if (key == null && !shapes.TryGetValue(shape, out key))
                {
                    shapes[shape] = key = "mesh" + shapes.Count;
                    shapeData[key] = new
                    {
                        vertices = shape.vertices.Select(V).ToArray(), shape.triangles, colors = shape.colors?.Select(C).ToArray(), forms = shape.forms?.Select(V).ToArray(), kinds = shape.uv?.Select(k => new[] { k.x, k.y }).ToArray(),
                        parts = shape.parts?.Select(p => new { p.mesh.model, matrix = p.transform.Rows }).ToArray()
                    };
                }
                meshes.Add(new { o.name, shape = key, matrix = M(o.transform), material });
            }
            Material floor = Object.FindObjectsByType<MeshRenderer>().Select(r => r.sharedMaterial).FirstOrDefault(m => m && m.values.TryGetValue("_MapTex", out object map) && map is Texture2D);
            object data = new
            {
                width = Screen.width, height = Screen.height,
                camera = camera is null ? null : new { camera.fieldOfView, near = camera.nearClipPlane, position = V(camera.transform.position), forward = V(camera.transform.forward), up = V(camera.transform.up), background = C(camera.backgroundColor) },
                fog = new { on = RenderSettings.fog, color = C(RenderSettings.fogColor), start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance },
                ambient = RenderSettings.ambientMode == Rendering.AmbientMode.Trilight ? new[] { C(RenderSettings.ambientLight), C(RenderSettings.ambientEquatorColor), C(RenderSettings.ambientGroundColor) } : new[] { C(RenderSettings.ambientLight), C(RenderSettings.ambientLight), C(RenderSettings.ambientLight) },
                glow = camera is object && camera.TryGetComponent(out Rendering.Universal.UniversalAdditionalCameraData extra) && extra.renderPostProcessing,
                shapes = shapeData, meshes, models, lights,
                globals = Shader.Globals.ToDictionary(g => g.Key, g => new[] { g.Value.x, g.Value.y, g.Value.z, g.Value.w }),
                sky = camera is object && camera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox ? Values(RenderSettings.skybox) : null,
                ground = floor is null ? null : new { map = Save((Texture2D)floor.values["_MapTex"], Path.GetDirectoryName(path)), values = Values(floor) }
            };
            File.WriteAllText(path, JsonSerializer.Serialize(data));
        }
        private static Dictionary<string, object> Values(Material m) => m.values.Where(v => !(v.Value is Texture)).ToDictionary(v => v.Key, v => v.Value is Color c ? C(c) : v.Value);
        private static float[] V(Vector3 v) => new[] { v.x, v.y, v.z };
        private static float[] C(Color c) => new[] { c.r, c.g, c.b, c.a };
        private static float[] M(Transform t) { var m = t.Matrix; return new[] { m.M11, m.M21, m.M31, m.M41, m.M12, m.M22, m.M32, m.M42, m.M13, m.M23, m.M33, m.M43 }; }
        private static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
        private static string Css(Color c) => $"rgba({(int)(Mathf.Clamp01(c.r) * 255f + 0.5f)},{(int)(Mathf.Clamp01(c.g) * 255f + 0.5f)},{(int)(Mathf.Clamp01(c.b) * 255f + 0.5f)},{F(Mathf.Clamp01(c.a))})";
        private static string Escape(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace("\"", "&quot;");
    }
}
