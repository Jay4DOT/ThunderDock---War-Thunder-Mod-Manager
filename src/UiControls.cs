using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ThunderDock
{
    public class TacticalTopStripe : Control
    {
        public TacticalTopStripe()
        {
            Height = 4;
            Dock = DockStyle.Top;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height));
            using (LinearGradientBrush lg = new LinearGradientBrush(r, Theme.Accent, Theme.AccentGlow2, 0f))
            {
                ColorBlend cb = new ColorBlend(3);
                cb.Colors = new Color[] { Theme.Accent, Theme.AccentGlow2, Theme.Emerald };
                cb.Positions = new float[] { 0f, 0.58f, 1f };
                lg.InterpolationColors = cb;
                e.Graphics.FillRectangle(lg, r);
            }
            using (Pen tick = new Pen(Color.FromArgb(90, 10, 12, 16), 2))
            {
                for (int x = 180; x < Width; x += 180)
                    e.Graphics.DrawLine(tick, x, 0, x, Height);
            }
        }
    }

    public class RedBoltBadge : Control
    {
        public RedBoltBadge()
        {
            Size = new Size(40, 40);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSidebar;
            e.Graphics.Clear(parentBg);

            Rectangle outer = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath gp = Theme.RoundedRect(outer, 11))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(34, 15, 20)))
            using (Pen border = new Pen(Color.FromArgb(230, 57, 70), 1.5f))
            {
                e.Graphics.FillPath(bg, gp);
                e.Graphics.DrawPath(border, gp);
            }

            float w = Width;
            float h = Height;
            PointF[] bolt = new PointF[]
            {
                new PointF(w * 0.57f, h * 0.15f),
                new PointF(w * 0.27f, h * 0.55f),
                new PointF(w * 0.48f, h * 0.55f),
                new PointF(w * 0.41f, h * 0.85f),
                new PointF(w * 0.73f, h * 0.43f),
                new PointF(w * 0.52f, h * 0.43f)
            };
            using (SolidBrush red = new SolidBrush(Color.FromArgb(230, 57, 70)))
                e.Graphics.FillPolygon(red, bolt);

            PointF[] core = new PointF[]
            {
                new PointF(w * 0.55f, h * 0.23f),
                new PointF(w * 0.34f, h * 0.52f),
                new PointF(w * 0.49f, h * 0.52f),
                new PointF(w * 0.45f, h * 0.75f),
                new PointF(w * 0.65f, h * 0.46f),
                new PointF(w * 0.51f, h * 0.46f)
            };
            using (SolidBrush hi = new SolidBrush(Color.FromArgb(255, 118, 126)))
                e.Graphics.FillPolygon(hi, core);
        }
    }

    public class SmoothFlowPanel : FlowLayoutPanel
    {
        public SmoothFlowPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            UpdateStyles();
            MouseEnter += delegate { if (!Focused && FindForm() != null && FindForm().ContainsFocus) Focus(); };
        }
    }
    // =========================================================================
    // Virtual Owner-Drawn Mod Grid (0 child HWNDs per card, 60fps even with 1000+ skins)
    // =========================================================================
    public class VirtualModGrid : Control
    {
        private readonly VScrollBar _vscroll;
        private readonly List<ModRecord> _items = new List<ModRecord>();
        private readonly Dictionary<string, Bitmap> _bmpCache = new Dictionary<string, Bitmap>();
        private readonly LinkedList<string> _lruOrder = new LinkedList<string>();
        private readonly HashSet<string> _loadingKeys = new HashSet<string>();
        private readonly object _cacheLock = new object();
        private const int MaxCachedBitmaps = 64;

        private Size _cardSize = new Size(256, 208);
        private bool _showBrowseCard = true;
        private bool _isSkinsMode = true;
        private string _selectedId = null;
        private string _wtDir = "";
        private int _hoverIndex = -1;
        private int _hoverSwitchIndex = -1;
        private int _dataToken = 0;

        private const int PadLeft = 20;
        private const int PadTop = 10;
        private const int PadRight = 14;
        private const int PadBottom = 20;
        private const int Gap = 14;

        private static readonly Font FontCardTitle = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        private static readonly Font FontCardSub = new Font("Segoe UI", 8f);
        private static readonly Font FontBadge = new Font("Segoe UI", 7.25f, FontStyle.Bold);
        private static readonly Font FontPlaceholder = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        private static readonly Font FontBrowsePlus = new Font("Segoe UI", 24f, FontStyle.Bold);
        private static readonly Font FontBrowseTitle = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        private static readonly Font FontBrowseSub = new Font("Segoe UI", 8.25f);

        public Action<string> OnSelectMod;
        public Action<ModRecord> OnToggleMod;
        public Action OnBrowseClick;

        public VirtualModGrid()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            UpdateStyles();
            BackColor = Theme.BgWindow;

            _vscroll = new VScrollBar { Dock = DockStyle.Right, Width = 16, Visible = false };
            _vscroll.Scroll += delegate { Invalidate(); };
            _vscroll.ValueChanged += delegate { Invalidate(); };
            Controls.Add(_vscroll);
        }

        public void SetData(List<ModRecord> items, Size cardSize, bool showBrowseCard, bool isSkinsMode, string selectedId, string wtDir)
        {
            bool sizeChanged = _cardSize != cardSize || _wtDir != wtDir;
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _cardSize = cardSize;
            _showBrowseCard = showBrowseCard;
            _isSkinsMode = isSkinsMode;
            _selectedId = selectedId;
            _wtDir = wtDir ?? "";
            _hoverIndex = -1;
            _hoverSwitchIndex = -1;

            if (sizeChanged) ClearBitmapCache();
            RecalcScrollBar();
            Invalidate();
        }

        public void SetSelectedId(string modId)
        {
            if (_selectedId == modId) return;
            _selectedId = modId;
            Invalidate();
        }

        public void ClearBitmapCache()
        {
            Interlocked.Increment(ref _dataToken);
            lock (_cacheLock)
            {
                foreach (Bitmap b in _bmpCache.Values)
                {
                    try { if (b != null) b.Dispose(); } catch { }
                }
                _bmpCache.Clear();
                _lruOrder.Clear();
                _loadingKeys.Clear();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearBitmapCache();
            base.Dispose(disposing);
        }

        private int TotalSlots { get { return (_showBrowseCard ? 1 : 0) + _items.Count; } }

        private int GetColumns()
        {
            int availW = ClientSize.Width - (_vscroll.Visible ? _vscroll.Width : 0) - PadLeft - PadRight;
            if (availW < _cardSize.Width) return 1;
            return Math.Max(1, (availW + Gap) / (_cardSize.Width + Gap));
        }

        private void RecalcScrollBar()
        {
            int total = TotalSlots;
            if (total == 0)
            {
                _vscroll.Visible = false;
                _vscroll.Value = 0;
                return;
            }
            int availW = ClientSize.Width - PadLeft - PadRight - 16;
            int cols = Math.Max(1, (availW + Gap) / (_cardSize.Width + Gap));
            int rows = (total + cols - 1) / cols;
            int contentH = PadTop + rows * (_cardSize.Height + Gap) + PadBottom;
            int viewH = Math.Max(1, ClientSize.Height);

            if (contentH <= viewH)
            {
                _vscroll.Visible = false;
                _vscroll.Value = 0;
            }
            else
            {
                _vscroll.Visible = true;
                _vscroll.Minimum = 0;
                _vscroll.LargeChange = Math.Max(40, viewH);
                _vscroll.SmallChange = 48;
                _vscroll.Maximum = contentH;
                int maxVal = Math.Max(0, contentH - viewH);
                if (_vscroll.Value > maxVal) _vscroll.Value = maxVal;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RecalcScrollBar();
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!_vscroll.Visible) return;
            int step = Math.Max(48, (_cardSize.Height + Gap) / 2);
            int delta = -(e.Delta / 120) * step;
            int maxVal = Math.Max(0, _vscroll.Maximum - _vscroll.LargeChange + 1);
            int next = Math.Max(0, Math.Min(maxVal, _vscroll.Value + delta));
            if (next != _vscroll.Value)
            {
                _vscroll.Value = next;
                Invalidate();
            }
        }

        private Rectangle GetSlotRect(int slotIdx, int cols, int scrollY)
        {
            int row = slotIdx / cols;
            int col = slotIdx % cols;
            int x = PadLeft + col * (_cardSize.Width + Gap);
            int y = PadTop + row * (_cardSize.Height + Gap) - scrollY;
            return new Rectangle(x, y, _cardSize.Width, _cardSize.Height);
        }

        private Rectangle GetSwitchRect(Rectangle cardRect)
        {
            int imgH = _cardSize.Height - 78;
            return new Rectangle(cardRect.X + _cardSize.Width - 56, cardRect.Y + imgH + 34, 44, 24);
        }

        private int HitTestSlot(Point pt, out bool hitSwitch)
        {
            hitSwitch = false;
            int total = TotalSlots;
            if (total == 0) return -1;
            int cols = GetColumns();
            int scrollY = _vscroll.Visible ? _vscroll.Value : 0;
            int rowH = _cardSize.Height + Gap;
            int yInContent = pt.Y + scrollY - PadTop;
            if (yInContent < 0) return -1;
            int row = yInContent / rowH;
            int xInContent = pt.X - PadLeft;
            if (xInContent < 0) return -1;
            int col = xInContent / (_cardSize.Width + Gap);
            if (col >= cols) return -1;
            int idx = row * cols + col;
            if (idx < 0 || idx >= total) return -1;

            Rectangle r = GetSlotRect(idx, cols, scrollY);
            if (!r.Contains(pt)) return -1;

            int modIdx = _showBrowseCard ? idx - 1 : idx;
            if (modIdx >= 0 && GetSwitchRect(r).Contains(pt)) hitSwitch = true;
            return idx;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            if (!Focused && FindForm() != null && FindForm().ContainsFocus) Focus();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hitSw;
            int idx = HitTestSlot(e.Location, out hitSw);
            int swIdx = hitSw ? idx : -1;
            Cursor = idx >= 0 ? Cursors.Hand : Cursors.Default;
            if (idx != _hoverIndex || swIdx != _hoverSwitchIndex)
            {
                _hoverIndex = idx;
                _hoverSwitchIndex = swIdx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverIndex != -1 || _hoverSwitchIndex != -1)
            {
                _hoverIndex = -1;
                _hoverSwitchIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            bool hitSw;
            int idx = HitTestSlot(e.Location, out hitSw);
            if (idx < 0) return;

            if (_showBrowseCard && idx == 0)
            {
                if (OnBrowseClick != null) OnBrowseClick();
                return;
            }

            int modIdx = _showBrowseCard ? idx - 1 : idx;
            if (modIdx < 0 || modIdx >= _items.Count) return;
            ModRecord mod = _items[modIdx];

            if (hitSw)
            {
                if (OnToggleMod != null) OnToggleMod(mod);
            }
            else
            {
                _selectedId = mod.Id;
                Invalidate();
                if (OnSelectMod != null) OnSelectMod(mod.Id);
            }
        }

        private Bitmap GetOrRequestBitmap(ModRecord mod, int cw, int ch)
        {
            string cacheKey = mod.Id + "|" + (mod.Thumbnail ?? "") + "|" + cw + "x" + ch;
            lock (_cacheLock)
            {
                Bitmap existing;
                if (_bmpCache.TryGetValue(cacheKey, out existing))
                {
                    return existing;
                }
                if (_loadingKeys.Contains(cacheKey)) return null;
                _loadingKeys.Add(cacheKey);
            }

            int token = _dataToken;
            string wtDirSnap = _wtDir;
            ModRecord modRef = mod;
            string thumbPath = mod.Thumbnail;

            ThreadPool.QueueUserWorkItem(delegate
            {
                Bitmap result = null;
                try
                {
                    if (!string.IsNullOrEmpty(thumbPath) && File.Exists(thumbPath))
                    {
                        Image raw = WTLiveClient.LoadImageFromPathOrUrl(thumbPath);
                        if (raw != null)
                        {
                            result = modRef.Type == "userskin" ? Theme.ResizeContainFull(raw, cw, ch) : Theme.ResizeCover(raw, cw, ch);
                            raw.Dispose();
                        }
                    }
                    else if (modRef.Type == "userskin" || modRef.Type == "usersight")
                    {
                        string livePostUrl;
                        string liveCover = modRef.Type == "userskin" ? VehicleArtResolver.TryFetchWtLiveCover(modRef, wtDirSnap, out livePostUrl) : null;
                        if (!string.IsNullOrEmpty(liveCover) && File.Exists(liveCover))
                        {
                            Image raw = WTLiveClient.LoadImageFromPathOrUrl(liveCover);
                            if (raw != null)
                            {
                                result = Theme.ResizeContainFull(raw, cw, ch);
                                raw.Dispose();
                            }
                        }
                        if (result == null)
                        {
                            string vehId;
                            string vehPath = VehicleArtResolver.GetOrFetchVehicleImagePath(modRef, wtDirSnap, out vehId);
                            if (!string.IsNullOrEmpty(vehPath) && File.Exists(vehPath))
                            {
                                Image raw = WTLiveClient.LoadImageFromPathOrUrl(vehPath);
                                if (raw != null)
                                {
                                    result = Theme.ResizeVehicleStudio(raw, cw, ch);
                                    raw.Dispose();
                                }
                            }
                        }
                    }
                }
                catch { }

                if (token != _dataToken || IsDisposed)
                {
                    if (result != null) { try { result.Dispose(); } catch { } }
                    return;
                }

                lock (_cacheLock)
                {
                    _loadingKeys.Remove(cacheKey);
                    if (result != null)
                    {
                        if (_bmpCache.ContainsKey(cacheKey))
                        {
                            try { _bmpCache[cacheKey].Dispose(); } catch { }
                            _bmpCache[cacheKey] = result;
                        }
                        else
                        {
                            _bmpCache[cacheKey] = result;
                            _lruOrder.AddLast(cacheKey);
                            while (_lruOrder.Count > MaxCachedBitmaps)
                            {
                                string oldest = _lruOrder.First.Value;
                                _lruOrder.RemoveFirst();
                                Bitmap oldBmp;
                                if (_bmpCache.TryGetValue(oldest, out oldBmp))
                                {
                                    _bmpCache.Remove(oldest);
                                    try { if (oldBmp != null) oldBmp.Dispose(); } catch { }
                                }
                            }
                        }
                    }
                }

                if (result != null && !IsDisposed && IsHandleCreated)
                {
                    try { BeginInvoke((Action)delegate { if (!IsDisposed) Invalidate(); }); } catch { }
                }
            });

            return null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Theme.BgWindow);

            // Signature Tactical Hangar Blueprint Micro-Grid & Top Cockpit Vignette
            if (ClientSize.Width > 0 && ClientSize.Height > 0)
            {
                Rectangle topGlow = new Rectangle(0, 0, ClientSize.Width, Math.Min(140, ClientSize.Height));
                using (LinearGradientBrush vg = new LinearGradientBrush(topGlow, Color.FromArgb(18, Theme.Accent), Color.FromArgb(0, Theme.BgWindow), 90f))
                    g.FillRectangle(vg, topGlow);

                int scrollOffset = (_vscroll.Visible ? _vscroll.Value : 0) % 36;
                using (SolidBrush dotBr = new SolidBrush(Color.FromArgb(20, 148, 163, 184)))
                {
                    for (int gx = 20; gx < ClientSize.Width - 16; gx += 36)
                    {
                        for (int gy = 16 - scrollOffset; gy < ClientSize.Height; gy += 36)
                        {
                            if (gy >= 0) g.FillRectangle(dotBr, gx, gy, 2, 2);
                        }
                    }
                }
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int total = TotalSlots;
            if (total == 0) return;

            int cols = GetColumns();
            int scrollY = _vscroll.Visible ? _vscroll.Value : 0;
            int rowH = _cardSize.Height + Gap;
            int firstRow = Math.Max(0, (scrollY - PadTop) / rowH);
            int lastRow = Math.Min((total - 1) / cols, (scrollY + ClientSize.Height - PadTop) / rowH + 1);

            for (int row = firstRow; row <= lastRow; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int idx = row * cols + col;
                    if (idx >= total) break;
                    Rectangle r = GetSlotRect(idx, cols, scrollY);
                    if (r.Bottom < 0 || r.Top > ClientSize.Height) continue;

                    if (_showBrowseCard && idx == 0)
                        DrawBrowseCard(g, r, idx == _hoverIndex);
                    else
                    {
                        int modIdx = _showBrowseCard ? idx - 1 : idx;
                        if (modIdx >= 0 && modIdx < _items.Count)
                            DrawModCard(g, r, _items[modIdx], idx == _hoverIndex, idx == _hoverSwitchIndex);
                    }
                }
            }
        }

        private void DrawBrowseCard(Graphics g, Rectangle r, bool hovered)
        {
            Color accent = _isSkinsMode ? Theme.Accent : Theme.Emerald;
            Color accentSoft = _isSkinsMode ? Theme.AccentSoft : Theme.EmeraldSoft;
            Color topFill = hovered ? Color.FromArgb(34, 24, 32) : Color.FromArgb(20, 22, 30);
            Color botFill = hovered ? Theme.BgSurfaceHov : Theme.BgSidebar;

            using (GraphicsPath gp = Theme.RoundedRect(r, 12))
            {
                GraphicsState st = g.Save();
                g.SetClip(gp);

                // Layered cockpit gradient + subtle diagonal stealth carbon hatch
                using (LinearGradientBrush bg = new LinearGradientBrush(r, topFill, botFill, 135f))
                    g.FillRectangle(bg, r);

                using (Pen hatch = new Pen(Color.FromArgb(hovered ? 22 : 12, accentSoft), 1))
                {
                    for (int d = -r.Height; d < r.Width + r.Height; d += 14)
                        g.DrawLine(hatch, r.X + d, r.Y, r.X + d - r.Height, r.Bottom);
                }

                // Radial glow behind targeting reticle
                int cx = r.X + r.Width / 2;
                int cy = r.Y + 72;
                using (GraphicsPath glowPath = new GraphicsPath())
                {
                    glowPath.AddEllipse(cx - 56, cy - 56, 112, 112);
                    using (PathGradientBrush pgb = new PathGradientBrush(glowPath))
                    {
                        pgb.CenterColor = Color.FromArgb(hovered ? 85 : 46, accent);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, accent) };
                        g.FillPath(pgb, glowPath);
                    }
                }
                g.Restore(st);

                // Outer border + glowing corner HUD brackets
                using (Pen p = new Pen(Color.FromArgb(hovered ? 235 : 140, accent), hovered ? 2f : 1.25f))
                    g.DrawPath(p, gp);
            }

            // Curved HUD corner arcs hugging the 12px rounded corners cleanly
            int arcD = 24;
            using (Pen bp = new Pen(accentSoft, 2f))
            {
                g.DrawArc(bp, r.X, r.Y, arcD, arcD, 180, 90);
                g.DrawArc(bp, r.Right - arcD, r.Y, arcD, arcD, 270, 90);
                g.DrawArc(bp, r.X, r.Bottom - arcD, arcD, arcD, 90, 90);
                g.DrawArc(bp, r.Right - arcD, r.Bottom - arcD, arcD, arcD, 0, 90);
            }

            // Top-left LIVE FEED telemetry badge
            Rectangle livePill = new Rectangle(r.X + 12, r.Y + 12, 74, 18);
            using (GraphicsPath lp = Theme.RoundedRect(livePill, 5))
            using (SolidBrush lbg = new SolidBrush(Color.FromArgb(200, 14, 17, 24)))
            using (Pen lbd = new Pen(Color.FromArgb(140, accent), 1))
            {
                g.FillPath(lbg, lp);
                g.DrawPath(lbd, lp);
            }
            using (SolidBrush dot = new SolidBrush(accentSoft))
                g.FillEllipse(dot, livePill.X + 6, livePill.Y + 6, 6, 6);
            TextRenderer.DrawText(g, "LIVE FEED", FontBadge, new Rectangle(livePill.X + 14, livePill.Y, livePill.Width - 14, livePill.Height),
                accentSoft, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            // Targeting Radar Reticle + compass ticks + '+' center
            int rcx = r.X + r.Width / 2;
            int rcy = r.Y + 72;
            using (Pen ring1 = new Pen(Color.FromArgb(hovered ? 200 : 125, accentSoft), 1.5f))
            using (Pen ring2 = new Pen(Color.FromArgb(hovered ? 95 : 50, accentSoft), 1f))
            {
                g.DrawEllipse(ring1, rcx - 20, rcy - 20, 40, 40);
                g.DrawEllipse(ring2, rcx - 31, rcy - 31, 62, 62);
                g.DrawLine(ring1, rcx - 36, rcy, rcx - 24, rcy);
                g.DrawLine(ring1, rcx + 24, rcy, rcx + 36, rcy);
                g.DrawLine(ring1, rcx, rcy - 36, rcx, rcy - 24);
                g.DrawLine(ring1, rcx, rcy + 24, rcx, rcy + 36);
            }
            using (Pen plusPen = new Pen(Color.White, 3.2f))
            {
                g.DrawLine(plusPen, rcx - 9, rcy, rcx + 9, rcy);
                g.DrawLine(plusPen, rcx, rcy - 9, rcx, rcy + 9);
            }
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                using (SolidBrush bTitle = new SolidBrush(Theme.TextPrimary))
                    g.DrawString(_isSkinsMode ? "WT Live Hangar" : "WT Live Armory", FontBrowseTitle, bTitle, new Rectangle(r.X + 10, r.Y + 114, r.Width - 20, 22), sf);
                using (SolidBrush bSub = new SolidBrush(Theme.TextMuted))
                    g.DrawString(_isSkinsMode ? "1-click vehicle camouflages" : "1-click sounds, sights & missions", FontBrowseSub, bSub, new Rectangle(r.X + 10, r.Y + 136, r.Width - 20, 18), sf);
            }

            // Bottom glowing CTA pill button
            Rectangle cta = new Rectangle(r.X + 26, r.Bottom - 40, r.Width - 52, 26);
            using (GraphicsPath cgp = Theme.RoundedRect(cta, 7))
            using (SolidBrush cbr = new SolidBrush(hovered ? accent : Color.FromArgb(190, accent)))
            using (Pen cbd = new Pen(accentSoft, 1))
            {
                g.FillPath(cbr, cgp);
                g.DrawPath(cbd, cgp);
            }
            TextRenderer.DrawText(g, "OPEN WT LIVE  →", FontBadge, cta, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void DrawModCard(Graphics g, Rectangle r, ModRecord mod, bool hovered, bool hoverSwitch)
        {
            bool sel = mod.Id == _selectedId;
            Color fill = sel ? Theme.BgSelected : (hovered ? Theme.BgSurfaceHov : Theme.BgSurface);
            Color border = sel ? Theme.Accent : (hovered ? Theme.BorderHover : Theme.BorderSubtle);
            int bw = sel ? 2 : 1;

            using (GraphicsPath gp = Theme.RoundedRect(r, 12))
            {
                using (SolidBrush br = new SolidBrush(fill)) g.FillPath(br, gp);
                using (Pen p = new Pen(border, bw)) g.DrawPath(p, gp);
            }

            int imgH = _cardSize.Height - 78;
            Rectangle imgRect = new Rectangle(r.X + 2, r.Y + 2, r.Width - 4, imgH);
            Color[] bCols = Theme.GetBadgeColors(mod.Type);
            string typeLbl = Theme.GetTypeLabel(mod.Type);

            Bitmap bmp = GetOrRequestBitmap(mod, imgRect.Width, imgRect.Height);
            GraphicsState st = g.Save();
            using (GraphicsPath imgGp = Theme.TopRoundedRect(imgRect, 10))
            {
                g.SetClip(imgGp);
                if (bmp != null)
                {
                    lock (_cacheLock)
                    {
                        try { g.DrawImage(bmp, imgRect); } catch { }
                    }
                }
                else
                {
                    using (LinearGradientBrush lgb = new LinearGradientBrush(imgRect, bCols[0], Theme.BgInput, 135f))
                        g.FillRectangle(lgb, imgRect);
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(205, 255, 255, 255)))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        g.DrawString(typeLbl, FontPlaceholder, sb, imgRect, sf);
                }
                // Cinematic bottom cover vignette fading seamlessly into the gunmetal card body
                Rectangle vigR = new Rectangle(imgRect.X, imgRect.Bottom - 28, imgRect.Width, 28);
                using (LinearGradientBrush vig = new LinearGradientBrush(vigR, Color.FromArgb(0, fill), fill, 90f))
                    g.FillRectangle(vig, vigR);
            }
            g.Restore(st);

            // Subtle top specular highlight & HUD Avionics Corner Reticles on hover/select
            using (Pen spec = new Pen(Color.FromArgb(26, 255, 255, 255), 1))
                g.DrawLine(spec, r.X + 12, r.Y + 1, r.Right - 12, r.Y + 1);

            if (sel || hovered)
            {
                Color retCol = sel ? Theme.AccentSoft : Color.FromArgb(175, Theme.AccentSoft);
                int arcD = 24;
                using (Pen rp = new Pen(retCol, 2f))
                {
                    g.DrawArc(rp, r.X, r.Y, arcD, arcD, 180, 90);
                    g.DrawArc(rp, r.Right - arcD, r.Y, arcD, arcD, 270, 90);
                    g.DrawArc(rp, r.X, r.Bottom - arcD, arcD, arcD, 90, 90);
                    g.DrawArc(rp, r.Right - arcD, r.Bottom - arcD, arcD, arcD, 0, 90);
                }
            }
            if (sel)
            {
                using (SolidBrush selBar = new SolidBrush(Theme.Accent))
                    g.FillRectangle(selBar, r.X + 1, r.Y + imgH + 10, 3, 46);
            }

            // Top-left type badge
            SizeF bsz = g.MeasureString(typeLbl, FontBadge);
            Rectangle badgeR = new Rectangle(imgRect.X + 8, imgRect.Y + 8, (int)bsz.Width + 12, 19);
            using (GraphicsPath bgp = Theme.RoundedRect(badgeR, 5))
            using (SolidBrush bbr = new SolidBrush(Color.FromArgb(228, bCols[0])))
                g.FillPath(bbr, bgp);
            using (SolidBrush fg = new SolidBrush(bCols[1]))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(typeLbl, FontBadge, fg, badgeR, sf);

            // Top-right BUGGED warning badge if health check flagged this mod
            if (string.Equals(mod.HealthStatus, "bugged", StringComparison.OrdinalIgnoreCase))
            {
                string warnLbl = "! BUGGED";
                SizeF wsz = g.MeasureString(warnLbl, FontBadge);
                int ww = (int)wsz.Width + 12;
                Rectangle warnR = new Rectangle(imgRect.Right - ww - 8, imgRect.Y + 8, ww, 19);
                using (GraphicsPath wgp = Theme.RoundedRect(warnR, 5))
                using (SolidBrush wbr = new SolidBrush(Color.FromArgb(235, 185, 28, 28)))
                    g.FillPath(wbr, wgp);
                using (SolidBrush wfg = new SolidBrush(Color.White))
                using (StringFormat wsf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    g.DrawString(warnLbl, FontBadge, wfg, warnR, wsf);
            }

            // Title & status
            Rectangle titleR = new Rectangle(r.X + 12, r.Y + imgH + 10, r.Width - 24, 22);
            TextRenderer.DrawText(g, mod.Name ?? "", FontCardTitle, titleR, Theme.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            string subTxt = (mod.Enabled ? "● " + I18n.T("active") : "○ " + I18n.T("disabled")) + "  •  " + (mod.InstalledAt ?? "");
            Rectangle subR = new Rectangle(r.X + 12, r.Y + imgH + 37, r.Width - 76, 18);
            TextRenderer.DrawText(g, subTxt, FontCardSub, subR, mod.Enabled ? Theme.EmeraldSoft : Theme.TextDim,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            // Pill toggle switch
            Rectangle swR = GetSwitchRect(r);
            Color trackCol = mod.Enabled ? (hoverSwitch ? Theme.EmeraldHover : Theme.Emerald) : (hoverSwitch ? Theme.BorderHover : Theme.BgInput);
            using (GraphicsPath tgp = Theme.RoundedRect(swR, swR.Height / 2))
            {
                using (SolidBrush tbr = new SolidBrush(trackCol)) g.FillPath(tbr, tgp);
                if (!mod.Enabled)
                {
                    using (Pen tp = new Pen(Theme.BorderSubtle, 1)) g.DrawPath(tp, tgp);
                }
            }
            int knobSize = swR.Height - 6;
            int knobX = mod.Enabled ? swR.Right - knobSize - 3 : swR.X + 3;
            using (SolidBrush kbr = new SolidBrush(Color.White))
                g.FillEllipse(kbr, knobX, swR.Y + 3, knobSize, knobSize);
        }
    }


    public class RoundedBox : Panel
    {
        public int Radius = 12;
        public Color FillColor = Theme.BgSurface;
        public Color BorderColor = Theme.BorderSubtle;
        public int BorderThickness = 1;
        public bool DashedBorder = false;

        public RoundedBox()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgWindow;
            e.Graphics.Clear(parentBg);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.RoundedRect(rect, Radius))
            using (SolidBrush br = new SolidBrush(FillColor))
            using (Pen pen = new Pen(BorderColor, BorderThickness))
            {
                if (DashedBorder) pen.DashStyle = DashStyle.Dash;
                e.Graphics.FillPath(br, path);
                if (rect.Width > 32 && rect.Height > 24 && !DashedBorder)
                {
                    using (Pen bevel = new Pen(Color.FromArgb(18, 255, 255, 255), 1))
                        e.Graphics.DrawLine(bevel, rect.X + Radius, rect.Y + 1, rect.Right - Radius, rect.Y + 1);
                }
                if (BorderThickness > 0 && BorderColor != Color.Transparent)
                    e.Graphics.DrawPath(pen, path);
            }
        }
    }

    public class CoverImageBox : Control
    {
        private static readonly Font FontPlaceholder = new Font("Segoe UI", 12.5f, FontStyle.Bold);
        private static readonly Font FontBadge = new Font("Segoe UI", 7.5f, FontStyle.Bold);

        private Image _image;
        public int TopRadius = 11;
        public bool FitFullImage = false;
        public string PlaceholderText = "MOD";
        public Color GradStart = Color.FromArgb(34, 24, 34);
        public Color GradEnd = Theme.BgInput;
        public string TopLeftBadge = "";
        public Color TopLeftBg = Color.FromArgb(20, 54, 90);
        public Color TopLeftFg = Color.FromArgb(125, 211, 252);
        public string CornerTag = "";
        public Color CornerTagBg = Theme.Emerald;
        public string TopRightBadge = "";
        public Color TopRightBg = Color.FromArgb(205, 16, 20, 30);

        public CoverImageBox()
        {
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        public void SetImage(Image img)
        {
            Image old = _image;
            _image = img;
            if (old != null && old != img) { try { old.Dispose(); } catch { } }
            Invalidate();
        }

        public void ClearImage()
        {
            if (_image != null)
            {
                Image old = _image;
                _image = null;
                try { old.Dispose(); } catch { }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClearImage();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSurface;
            e.Graphics.Clear(parentBg);

            Rectangle r = new Rectangle(0, 0, Width, Height);
            using (GraphicsPath clip = Theme.TopRoundedRect(r, TopRadius))
            {
                e.Graphics.SetClip(clip);
                if (_image != null)
                {
                    if (FitFullImage)
                    {
                        using (SolidBrush bg = new SolidBrush(Color.FromArgb(16, 19, 26)))
                            e.Graphics.FillRectangle(bg, r);
                        float scale = Math.Min((float)Width / _image.Width, (float)Height / _image.Height);
                        int dw = Math.Max(1, (int)Math.Round(_image.Width * scale));
                        int dh = Math.Max(1, (int)Math.Round(_image.Height * scale));
                        e.Graphics.DrawImage(_image, (Width - dw) / 2, (Height - dh) / 2, dw, dh);
                    }
                    else
                    {
                        float scale = Math.Max((float)Width / _image.Width, (float)Height / _image.Height);
                        int dw = (int)Math.Ceiling(_image.Width * scale);
                        int dh = (int)Math.Ceiling(_image.Height * scale);
                        e.Graphics.DrawImage(_image, (Width - dw) / 2, (Height - dh) / 2, dw, dh);

                        Rectangle scrim = new Rectangle(0, Height - 36, Width, 36);
                        using (LinearGradientBrush sb = new LinearGradientBrush(scrim, Color.FromArgb(0, 11, 13, 17), Color.FromArgb(165, 11, 13, 17), 90f))
                            e.Graphics.FillRectangle(sb, scrim);
                    }
                }
                else
                {
                    using (LinearGradientBrush lg = new LinearGradientBrush(r, GradStart, GradEnd, 135f))
                        e.Graphics.FillRectangle(lg, r);
                    TextRenderer.DrawText(e.Graphics, PlaceholderText, FontPlaceholder, r, Color.FromArgb(120, 235, 240, 250),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                if (!string.IsNullOrEmpty(TopLeftBadge))
                {
                    int bw = Math.Max(52, TextRenderer.MeasureText(TopLeftBadge, FontBadge).Width + 14);
                    Rectangle br = new Rectangle(8, 8, bw, 22);
                    using (GraphicsPath bp = Theme.RoundedRect(br, 6))
                    using (SolidBrush bb = new SolidBrush(Color.FromArgb(228, TopLeftBg)))
                        e.Graphics.FillPath(bb, bp);
                    TextRenderer.DrawText(e.Graphics, TopLeftBadge, FontBadge, br, TopLeftFg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }

                string rightText = !string.IsNullOrEmpty(TopRightBadge) ? TopRightBadge : CornerTag;
                Color rightBg = !string.IsNullOrEmpty(TopRightBadge) ? TopRightBg : Color.FromArgb(225, CornerTagBg);
                if (!string.IsNullOrEmpty(rightText))
                {
                    int rw = Math.Max(36, TextRenderer.MeasureText(rightText, FontBadge).Width + 14);
                    Rectangle tr = new Rectangle(Width - rw - 8, 8, rw, 22);
                    using (GraphicsPath tp = Theme.RoundedRect(tr, 6))
                    using (SolidBrush tb = new SolidBrush(rightBg))
                        e.Graphics.FillPath(tb, tp);
                    TextRenderer.DrawText(e.Graphics, rightText, FontBadge, tr, Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                }
                e.Graphics.ResetClip();
            }
        }
    }

    public class SmoothButton : Control
    {
        public Color NormalBg;
        public Color HoverBg;
        public Color BorderCol;
        public int Radius = 8;
        public bool LeftAlign = false;
        public bool ShowActiveBar = false;
        public string RightBadge = "";
        private bool _hover;
        private bool _pressed;

        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }

        public SmoothButton(string text, Color normalBg, Color hoverBg, Color borderCol)
        {
            Text = text;
            NormalBg = normalBg;
            HoverBg = hoverBg;
            BorderCol = borderCol;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            MouseEnter += delegate { _hover = true; Invalidate(); };
            MouseLeave += delegate { _hover = false; _pressed = false; Invalidate(); };
            MouseDown += delegate { _pressed = true; Invalidate(); };
            MouseUp += delegate { _pressed = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgWindow;
            e.Graphics.Clear(parentBg);

            Color fill = !Enabled ? Color.FromArgb(24, 28, 38) : (_pressed ? HoverBg : (_hover ? HoverBg : NormalBg));
            Color border = !Enabled ? Color.FromArgb(36, 42, 54) : (_hover && BorderCol != Color.Transparent ? Theme.AccentSoft : BorderCol);

            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = Theme.RoundedRect(rect, Radius))
            {
                if (fill != Color.Transparent)
                {
                    using (SolidBrush br = new SolidBrush(fill)) e.Graphics.FillPath(br, path);
                    if (Enabled && rect.Height > 12)
                    {
                        Rectangle sheenR = new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 2);
                        using (LinearGradientBrush sheen = new LinearGradientBrush(sheenR, Color.FromArgb(_hover ? 36 : 22, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f))
                        {
                            GraphicsState st = e.Graphics.Save();
                            e.Graphics.SetClip(path);
                            e.Graphics.FillRectangle(sheen, sheenR);
                            e.Graphics.Restore(st);
                        }
                    }
                }
                if (border != Color.Transparent)
                {
                    using (Pen pen = new Pen(border, 1)) e.Graphics.DrawPath(pen, path);
                }
            }

            if (ShowActiveBar)
            {
                using (SolidBrush bar = new SolidBrush(Theme.Accent))
                    e.Graphics.FillRectangle(bar, 2, 8, 3, Height - 16);
            }

            Color txtCol = Enabled ? ForeColor : Theme.TextDim;
            if (LeftAlign)
            {
                Rectangle textRect = new Rectangle(14, 0, Width - (string.IsNullOrEmpty(RightBadge) ? 20 : 54), Height);
                TextRenderer.DrawText(e.Graphics, Text, Font, textRect, txtCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

                if (!string.IsNullOrEmpty(RightBadge))
                {
                    Rectangle badgeRect = new Rectangle(Width - 42, (Height - 20) / 2, 32, 20);
                    using (GraphicsPath bp = Theme.RoundedRect(badgeRect, 10))
                    using (SolidBrush bb = new SolidBrush(ShowActiveBar ? Theme.Accent : Theme.BgInput))
                        e.Graphics.FillPath(bb, bp);
                    using (Font bf = new Font("Segoe UI", 8f, FontStyle.Bold))
                        TextRenderer.DrawText(e.Graphics, RightBadge, bf, badgeRect, ShowActiveBar ? Color.White : Theme.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
            else
            {
                TextRenderer.DrawText(e.Graphics, Text, Font, rect, txtCol,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    public class PillSwitch : Control
    {
        private bool _checked;
        private bool _hover;

        public bool Checked
        {
            get { return _checked; }
            set { _checked = value; Invalidate(); }
        }

        public PillSwitch(bool isChecked)
        {
            _checked = isChecked;
            Size = new Size(44, 22);
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            MouseEnter += delegate { _hover = true; Invalidate(); };
            MouseLeave += delegate { _hover = false; Invalidate(); };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSurface;
            e.Graphics.Clear(parentBg);

            Rectangle r = new Rectangle(1, 1, Width - 3, Height - 3);
            Color fill = _checked ? (_hover ? Theme.EmeraldSoft : Theme.Emerald) : (_hover ? Color.FromArgb(48, 54, 70) : Color.FromArgb(34, 39, 52));
            Color border = _checked ? Theme.EmeraldSoft : (_hover ? Theme.BorderHover : Color.FromArgb(54, 62, 82));

            using (GraphicsPath path = Theme.RoundedRect(r, 10))
            using (SolidBrush br = new SolidBrush(fill))
            using (Pen pen = new Pen(border, 1))
            {
                e.Graphics.FillPath(br, path);
                e.Graphics.DrawPath(pen, path);
            }
            int knobX = _checked ? Width - 19 : 3;
            using (SolidBrush kb = new SolidBrush(_checked ? Color.White : Color.FromArgb(176, 186, 204)))
                e.Graphics.FillEllipse(kb, knobX, 3, 16, 16);
        }
    }

    public class RoundedSearchBox : RoundedBox
    {
        public readonly TextBox Inner;

        public RoundedSearchBox(string placeholder)
        {
            Height = 36;
            Radius = 9;
            FillColor = Theme.BgInput;
            BorderColor = Theme.BorderSubtle;
            Padding = new Padding(12, 8, 12, 6);

            Inner = new TextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Theme.BgInput,
                ForeColor = Theme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9.5f)
            };
            Inner.GotFocus += delegate { BorderColor = Theme.Accent; Invalidate(); };
            Inner.LostFocus += delegate { BorderColor = Theme.BorderSubtle; Invalidate(); };
            Inner.HandleCreated += delegate { NativeWin.SetPlaceholder(Inner, placeholder); };
            Controls.Add(Inner);
        }

        public void RefreshTheme(string placeholder)
        {
            FillColor = Theme.BgInput;
            BorderColor = Theme.BorderSubtle;
            Inner.BackColor = Theme.BgInput;
            Inner.ForeColor = Theme.TextPrimary;
            NativeWin.SetPlaceholder(Inner, placeholder);
            Invalidate();
        }
    }

    public class ModernProgressBar : Control
    {
        private int _value;
        public int Value
        {
            get { return _value; }
            set { _value = Math.Max(0, Math.Min(100, value)); Invalidate(); }
        }

        public ModernProgressBar()
        {
            Height = 8;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color parentBg = Parent != null ? Parent.BackColor : Theme.BgSidebar;
            e.Graphics.Clear(parentBg);

            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath tp = Theme.RoundedRect(track, 4))
            using (SolidBrush tb = new SolidBrush(Theme.BgInput))
                e.Graphics.FillPath(tb, tp);

            if (_value > 0)
            {
                int fw = Math.Max(8, (int)((Width - 1) * (_value / 100.0)));
                Rectangle fill = new Rectangle(0, 0, fw, Height - 1);
                using (GraphicsPath fp = Theme.RoundedRect(fill, 4))
                using (LinearGradientBrush fb = new LinearGradientBrush(fill, Theme.Accent, Theme.AccentGlow2, 0f))
                    e.Graphics.FillPath(fb, fp);
            }
        }
    }

    public class DarkPromptDialog : Form
    {
        public string InputText { get; private set; }

        public DarkPromptDialog(string title, string labelText, string initialValue)
        {
            Text = title;
            Size = new Size(440, 190);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.BgSidebar;
            ForeColor = Theme.TextPrimary;
            Font = new Font("Segoe UI", 9.5f);

            HandleCreated += delegate { NativeWin.ApplyDarkTitleBar(this, Theme.BgSidebar); };

            Label lbl = new Label { Text = labelText, Location = new Point(20, 18), AutoSize = true, ForeColor = Theme.TextMuted };
            RoundedSearchBox box = new RoundedSearchBox("Enter value...") { Location = new Point(20, 44), Width = 384, Height = 36 };
            box.Inner.Text = initialValue ?? "";

            SmoothButton btnCancel = new SmoothButton("Cancel", Theme.BgSurface, Theme.BgSurfaceHov, Theme.BorderSubtle) { Location = new Point(220, 98), Size = new Size(88, 34) };
            btnCancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };

            SmoothButton btnOk = new SmoothButton("Save", Theme.Accent, Theme.AccentHover, Theme.AccentSoft) { Location = new Point(316, 98), Size = new Size(88, 34) };
            btnOk.Click += delegate { InputText = box.Inner.Text.Trim(); DialogResult = DialogResult.OK; Close(); };

            box.Inner.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; InputText = box.Inner.Text.Trim(); DialogResult = DialogResult.OK; Close(); }
                else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            };

            Controls.Add(lbl);
            Controls.Add(box);
            Controls.Add(btnCancel);
            Controls.Add(btnOk);
        }
    }

    // =========================================================================
    // In-Place Self-Updater (Drag-and-Drop .zip/.cs or Online URL)
    // =========================================================================

    internal sealed class TacticalMenuRenderer : ToolStripProfessionalRenderer
    {
        public TacticalMenuRenderer() : base(new TacticalColorTable()) { }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            Rectangle r = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
            if (e.Item.Selected)
            {
                using (SolidBrush br = new SolidBrush(Theme.BgSelected))
                    e.Graphics.FillRectangle(br, r);
                using (Pen p = new Pen(Theme.Accent, 1))
                    e.Graphics.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
            }
            else
            {
                using (SolidBrush br = new SolidBrush(Theme.BgSidebar))
                    e.Graphics.FillRectangle(br, e.Item.ContentRectangle);
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.White : Theme.TextPrimary;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(Theme.BorderSubtle, 1))
                e.Graphics.DrawRectangle(p, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
        }

        private sealed class TacticalColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.BgSidebar; } }
            public override Color ImageMarginGradientBegin { get { return Theme.BgSidebar; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.BgSidebar; } }
            public override Color ImageMarginGradientEnd { get { return Theme.BgSidebar; } }
            public override Color MenuBorder { get { return Theme.BorderSubtle; } }
            public override Color MenuItemBorder { get { return Theme.Accent; } }
            public override Color MenuItemSelected { get { return Theme.BgSelected; } }
            public override Color SeparatorDark { get { return Theme.BorderSubtle; } }
            public override Color SeparatorLight { get { return Theme.BorderSubtle; } }
        }
    }

}
