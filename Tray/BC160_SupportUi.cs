// BC160_SupportUi.cs — Modern Animated Support Chat UI with Rich Markdown, Streaming Text, Multi-Chat & Pop-ups
// Pure WinForms GDI+ double-buffered controls matching AMD Software: Adrenalin Edition dark theme.
// C# 5 compatible (.NET Framework 4.x csc.exe, zero external dependencies).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BC160Updater
{
    // =========================================================================
    // Floating Animated Pop-up Notification (Toast)
    // =========================================================================
    internal sealed class SupportToastPopup : Control
    {
        private string _title = "";
        private string _body  = "";
        private Color  _accent = Theme.OkGreen;
        private readonly System.Windows.Forms.Timer _timer;
        private int _phase = 0; // 0=hidden, 1=sliding in, 2=holding, 3=sliding out
        private float _t = 0f;
        private int _holdTicks = 0;
        private int _targetX, _targetY;
        private bool _hoverClose;

        public SupportToastPopup()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(340, 62);
            Visible = false;
            Cursor = Cursors.Hand;
            _timer = new System.Windows.Forms.Timer { Interval = 16 };
            _timer.Tick += OnTick;
        }

        public void ShowToast(Control host, string title, string body, Color accent)
        {
            if (host == null || host.IsDisposed) return;
            _title  = title ?? "";
            _body   = body ?? "";
            _accent = accent;
            _targetX = host.Width - Width - 18;
            _targetY = 44;
            _t = 0f;
            _holdTicks = 0;
            _phase = 1;
            Location = new Point(_targetX + 40, _targetY);
            Visible = true;
            BringToFront();
            _timer.Start();
            Invalidate();
        }

        public void Dismiss()
        {
            if (_phase == 0) return;
            _phase = 3;
            _t = 0f;
            _timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_phase == 1)
            {
                _t = Math.Min(1f, _t + 0.14f);
                float ease = 1f - (1f - _t) * (1f - _t) * (1f - _t);
                Location = new Point(_targetX + (int)((1f - ease) * 44f), _targetY);
                if (_t >= 1f) { _phase = 2; _holdTicks = 0; }
                Invalidate();
            }
            else if (_phase == 2)
            {
                _holdTicks++;
                if (_holdTicks >= 240) { _phase = 3; _t = 0f; }
            }
            else if (_phase == 3)
            {
                _t = Math.Min(1f, _t + 0.12f);
                float ease = _t * _t;
                Location = new Point(_targetX + (int)(ease * 60f), _targetY);
                if (_t >= 1f)
                {
                    _phase = 0;
                    Visible = false;
                    _timer.Stop();
                }
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool hc = e.X >= Width - 28 && e.Y <= 26;
            if (hc != _hoverClose) { _hoverClose = hc; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            Dismiss();
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var bg = new SolidBrush(Color.FromArgb(34, 34, 36)))
                g.FillRectangle(bg, 0, 0, Width, Height);
            using (var pen = new Pen(Color.FromArgb(68, 68, 72), 1))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            using (var ab = new SolidBrush(_accent))
                g.FillRectangle(ab, 0, 0, 4, Height);

            TextRenderer.DrawText(g, _title, Theme.FontBodyBold, new Rectangle(14, 9, Width - 42, 20), Color.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, _body, Theme.FontSmall, new Rectangle(14, 30, Width - 28, 24), Theme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(g, "×", Theme.FontBodyBold, new Rectangle(Width - 26, 4, 22, 22),
                _hoverClose ? Color.White : Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _timer != null) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // Multi-Chat History Sidebar List
    // =========================================================================
    internal sealed class ChatHistoryListControl : Control
    {
        private List<SupportChatSession> _sessions = new List<SupportChatSession>();
        private string _activeId = "";
        private int _scrollY = 0;
        private int _hoverIdx = -1;
        private bool _hoverDel = false;
        private const int RowH = 52;

        public event Action<string> SessionSelected;
        public event Action<string> SessionDeleted;
        public bool IsRu = true;

        public ChatHistoryListControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.BgPanel;
            Cursor = Cursors.Hand;
        }

        public void SetSessions(List<SupportChatSession> sessions, string activeId)
        {
            _sessions = sessions ?? new List<SupportChatSession>();
            _activeId = activeId ?? "";
            ClampScroll();
            Invalidate();
        }

        private void ClampScroll()
        {
            int maxScroll = Math.Max(0, _sessions.Count * RowH - Height);
            if (_scrollY < 0) _scrollY = 0;
            if (_scrollY > maxScroll) _scrollY = maxScroll;
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _scrollY -= Math.Sign(e.Delta) * 36;
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int idx = (e.Y + _scrollY) / RowH;
            if (idx < 0 || idx >= _sessions.Count) idx = -1;
            bool del = idx >= 0 && e.X >= Width - 28;
            if (idx != _hoverIdx || del != _hoverDel)
            {
                _hoverIdx = idx;
                _hoverDel = del;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIdx = -1;
            _hoverDel = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            int idx = (e.Y + _scrollY) / RowH;
            if (idx < 0 || idx >= _sessions.Count) return;
            string id = _sessions[idx].Id;
            if (e.X >= Width - 28)
            {
                if (SessionDeleted != null) SessionDeleted(id);
            }
            else
            {
                if (SessionSelected != null) SessionSelected(id);
            }
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);

            if (_sessions.Count == 0)
            {
                TextRenderer.DrawText(g, SLoc.T("no_chats"), Theme.FontSmall,
                    new Rectangle(10, 16, Width - 20, 24), Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            g.SmoothingMode = SmoothingMode.AntiAlias;
            for (int i = 0; i < _sessions.Count; i++)
            {
                int y = i * RowH - _scrollY;
                if (y + RowH < 0 || y > Height) continue;

                var s = _sessions[i];
                bool isSel = string.Equals(s.Id, _activeId, StringComparison.OrdinalIgnoreCase);
                bool isHov = (i == _hoverIdx);

                Color bg = isSel ? Color.FromArgb(42, 20, 22) : (isHov ? Color.FromArgb(35, 35, 37) : Theme.BgPanel);
                using (var br = new SolidBrush(bg))
                    g.FillRectangle(br, 0, y, Width, RowH - 2);

                if (isSel)
                    using (var ab = new SolidBrush(Theme.AmdRed))
                        g.FillRectangle(ab, 0, y, 3, RowH - 2);

                using (var sep = new Pen(Theme.Divider, 1))
                    g.DrawLine(sep, 8, y + RowH - 2, Width - 8, y + RowH - 2);

                Color dotCol = Theme.TextMuted;
                if (s.Status == "resolved") dotCol = Theme.OkGreen;
                else if (s.Status == "not_driver") dotCol = Theme.WarnAmber;
                else if (s.Status == "escalated") dotCol = Theme.AmdRed;
                using (var dbr = new SolidBrush(dotCol))
                    g.FillEllipse(dbr, 12, y + 14, 7, 7);

                string title = string.IsNullOrWhiteSpace(s.Title) ? SLoc.T("new_dialog") : s.Title;
                TextRenderer.DrawText(g, title, isSel ? Theme.FontBodyBold : Theme.FontBody,
                    new Rectangle(26, y + 7, Width - 54, 20), isSel ? Color.White : Theme.TextPrimary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                string sub = s.UpdatedAt ?? "";
                if (s.Status == "resolved") sub += SLoc.T("st_solved");
                else if (s.Status == "not_driver") sub += SLoc.T("st_not_driver");
                else if (s.Status == "escalated") sub += SLoc.T("st_escalated");

                TextRenderer.DrawText(g, sub, Theme.FontSmall,
                    new Rectangle(26, y + 27, Width - 54, 18), Theme.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                if (isHov)
                {
                    TextRenderer.DrawText(g, "×", Theme.FontBodyBold, new Rectangle(Width - 26, y + 12, 22, 24),
                        _hoverDel ? Theme.AmdRed : Theme.TextSecondary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
    }

    // =========================================================================
    // Rich Markdown Layout & Rendering Engine (Headings, Bold, Code Chips, Lists)
    // =========================================================================
    internal static class RichMdRenderer
    {
        private static readonly Font FontH1   = new Font(Theme.FontBodyBold.FontFamily, 10.75f, FontStyle.Bold);
        private static readonly Font FontH2   = new Font(Theme.FontBodyBold.FontFamily, 10.0f,  FontStyle.Bold);
        private static readonly Font FontBody = new Font(Theme.FontBody.FontFamily,     9.25f,  FontStyle.Regular);
        private static readonly Font FontBold = new Font(Theme.FontBodyBold.FontFamily, 9.25f,  FontStyle.Bold);
        private static readonly Font FontCode = new Font("Consolas",                    8.5f,   FontStyle.Regular);

        private const TextFormatFlags MeasureFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;

        internal sealed class Run
        {
            public string Text;
            public int Kind; // 0=normal, 1=bold, 2=code, 3=h1, 4=h2
            public int X, Y, W, H;
        }

        internal sealed class LineMarker
        {
            public int Kind; // 1=bullet, 2=number, 3=heading_underline, 4=hr
            public string Label;
            public int X, Y, W;
            public Color Color;
        }

        internal sealed class LayoutDoc
        {
            public readonly List<Run> Runs = new List<Run>();
            public readonly List<LineMarker> Markers = new List<LineMarker>();
            public int TotalHeight;
            public int MaxUsedWidth;
            public int LastCursorX;
            public int LastCursorY;
            public int LastCursorH = 16;
        }

        private sealed class InlineSeg
        {
            public string Text;
            public int Kind; // 0=normal, 1=bold, 2=code
        }

        public static LayoutDoc Layout(string rawText, int maxWidth, Color accentColor)
        {
            var doc = new LayoutDoc();
            if (maxWidth < 80) maxWidth = 80;
            if (string.IsNullOrEmpty(rawText))
            {
                doc.TotalHeight = 18;
                doc.MaxUsedWidth = 80;
                return doc;
            }

            string normalized = rawText.Replace("\r\n", "\n").Replace("\r", "\n");
            string[] lines = normalized.Split('\n');

            int y = 0;
            int maxUsedW = 0;

            for (int li = 0; li < lines.Length; li++)
            {
                string rawLine = lines[li];
                string trimmed = rawLine.Trim();

                if (trimmed.Length == 0)
                {
                    if (y > 0) y += 7;
                    continue;
                }

                // Horizontal rule
                if (trimmed == "---" || trimmed == "***" || trimmed == "___")
                {
                    y += 4;
                    doc.Markers.Add(new LineMarker { Kind = 4, X = 0, Y = y, W = maxWidth, Color = Color.FromArgb(56, 56, 62) });
                    y += 8;
                    if (maxWidth > maxUsedW) maxUsedW = maxWidth;
                    continue;
                }

                // Headings (# / ## / ### / ####)
                Match hm = Regex.Match(trimmed, @"^(#{1,4})\s*(.+)$");
                if (hm.Success)
                {
                    int level = hm.Groups[1].Value.Length;
                    string hText = hm.Groups[2].Value.Replace("**", "").Replace("`", "").Trim();
                    if (y > 0) y += 8;
                    int baseKind = (level <= 2) ? 3 : 4;
                    int lineH = (level <= 2) ? 22 : 20;
                    var segs = new List<InlineSeg> { new InlineSeg { Text = hText, Kind = baseKind } };
                    int usedW;
                    y = LayoutWrappedSegments(doc, segs, 0, maxWidth, y, lineH, baseKind, out usedW);
                    if (usedW > maxUsedW) maxUsedW = usedW;

                    // Crisp subtle underline under headings
                    doc.Markers.Add(new LineMarker
                    {
                        Kind  = 3,
                        X     = 0,
                        Y     = y + 1,
                        W     = Math.Min(maxWidth, Math.Max(110, usedW)),
                        Color = Color.FromArgb(72, accentColor.R, accentColor.G, accentColor.B)
                    });
                    y += 7;
                    continue;
                }

                // Bullet list (- , * , • )
                Match bm = Regex.Match(rawLine, @"^\s*[-*•]\s+(.+)$");
                if (bm.Success)
                {
                    string itemText = bm.Groups[1].Value;
                    doc.Markers.Add(new LineMarker { Kind = 1, X = 3, Y = y + 7, Color = accentColor });
                    var segs = ParseInline(itemText);
                    int usedW;
                    y = LayoutWrappedSegments(doc, segs, 17, maxWidth, y, 20, 0, out usedW);
                    if (17 + usedW > maxUsedW) maxUsedW = 17 + usedW;
                    y += 3;
                    continue;
                }

                // Numbered list (1. , 2. , ...)
                Match nm = Regex.Match(rawLine, @"^\s*(\d+\.)\s+(.+)$");
                if (nm.Success)
                {
                    string numLbl = nm.Groups[1].Value;
                    string itemText = nm.Groups[2].Value;
                    int numW = Math.Max(22, MeasureTextWidth(numLbl, FontBold) + 6);
                    doc.Markers.Add(new LineMarker { Kind = 2, Label = numLbl, X = 0, Y = y, W = numW, Color = accentColor });
                    var segs = ParseInline(itemText);
                    int usedW;
                    y = LayoutWrappedSegments(doc, segs, numW, maxWidth, y, 20, 0, out usedW);
                    if (numW + usedW > maxUsedW) maxUsedW = numW + usedW;
                    y += 3;
                    continue;
                }

                // Normal paragraph
                var pSegs = ParseInline(trimmed);
                int pUsedW;
                y = LayoutWrappedSegments(doc, pSegs, 0, maxWidth, y, 20, 0, out pUsedW);
                if (pUsedW > maxUsedW) maxUsedW = pUsedW;
                y += 3;
            }

            doc.TotalHeight = Math.Max(20, y);
            doc.MaxUsedWidth = Math.Min(maxWidth, Math.Max(80, maxUsedW));
            if (doc.Runs.Count > 0)
            {
                var last = doc.Runs[doc.Runs.Count - 1];
                doc.LastCursorX = last.X + last.W + 2;
                doc.LastCursorY = last.Y + 2;
                doc.LastCursorH = Math.Max(13, last.H - 4);
            }
            return doc;
        }

        private static List<InlineSeg> ParseInline(string text)
        {
            var segs = new List<InlineSeg>();
            if (string.IsNullOrEmpty(text)) return segs;

            int i = 0;
            int n = text.Length;
            while (i < n)
            {
                // Inline code `...`
                if (text[i] == '`')
                {
                    int close = text.IndexOf('`', i + 1);
                    if (close > i + 1)
                    {
                        segs.Add(new InlineSeg { Text = text.Substring(i + 1, close - i - 1), Kind = 2 });
                        i = close + 1;
                        continue;
                    }
                    // Unclosed trailing backtick during streaming — render gracefully as code without showing raw `
                    if (i + 1 < n)
                    {
                        segs.Add(new InlineSeg { Text = text.Substring(i + 1), Kind = 2 });
                    }
                    break;
                }

                // Bold **...**
                if (i + 1 < n && text[i] == '*' && text[i + 1] == '*')
                {
                    int close = text.IndexOf("**", i + 2, StringComparison.Ordinal);
                    if (close > i + 2)
                    {
                        segs.Add(new InlineSeg { Text = text.Substring(i + 2, close - i - 2), Kind = 1 });
                        i = close + 2;
                        continue;
                    }
                    // Unclosed trailing ** during streaming — render gracefully as bold without raw **
                    if (i + 2 < n)
                    {
                        segs.Add(new InlineSeg { Text = text.Substring(i + 2), Kind = 1 });
                    }
                    break;
                }

                // Plain text up to next ` or **
                int next = n;
                int nextTick = text.IndexOf('`', i);
                if (nextTick >= 0 && nextTick < next) next = nextTick;
                int nextBold = text.IndexOf("**", i, StringComparison.Ordinal);
                if (nextBold >= 0 && nextBold < next) next = nextBold;

                if (next == i)
                {
                    // Single stray character
                    segs.Add(new InlineSeg { Text = text.Substring(i, 1), Kind = 0 });
                    i++;
                }
                else
                {
                    segs.Add(new InlineSeg { Text = text.Substring(i, next - i), Kind = 0 });
                    i = next;
                }
            }
            return segs;
        }

        private static int LayoutWrappedSegments(LayoutDoc doc, List<InlineSeg> segs, int indentX, int maxWidth, int startY, int lineH, int forceKind, out int maxLineW)
        {
            int curX = indentX;
            int curY = startY;
            int availRight = maxWidth;
            maxLineW = 0;

            foreach (var seg in segs)
            {
                int kind = (forceKind != 0) ? forceKind : seg.Kind;
                Font f = FontForKind(kind);

                // Code chips stay intact if they fit on a fresh line
                if (kind == 2)
                {
                    string codeTxt = seg.Text;
                    int chipW = MeasureTextWidth(codeTxt, f) + 10;
                    if (curX > indentX && curX + chipW > availRight)
                    {
                        curX = indentX;
                        curY += lineH;
                    }
                    if (chipW > availRight - indentX && codeTxt.Length > 12)
                    {
                        // Truncate/wrap extra-long code path cleanly across lines
                        int pos = 0;
                        while (pos < codeTxt.Length)
                        {
                            int take = FitCharCount(codeTxt.Substring(pos), f, Math.Max(40, availRight - curX - 10));
                            if (take < 1) take = 1;
                            string part = codeTxt.Substring(pos, take);
                            int pw = MeasureTextWidth(part, f) + 10;
                            doc.Runs.Add(new Run { Text = part, Kind = 2, X = curX, Y = curY, W = pw, H = lineH });
                            curX += pw + 2;
                            if (curX - indentX > maxLineW) maxLineW = curX - indentX;
                            pos += take;
                            if (pos < codeTxt.Length) { curX = indentX; curY += lineH; }
                        }
                    }
                    else
                    {
                        doc.Runs.Add(new Run { Text = codeTxt, Kind = 2, X = curX, Y = curY, W = chipW, H = lineH });
                        curX += chipW + 2;
                        if (curX - indentX > maxLineW) maxLineW = curX - indentX;
                    }
                    continue;
                }

                // Tokenize into words + spaces so wrapping preserves exact spacing
                MatchCollection tokens = Regex.Matches(seg.Text, @"\S+|\s+");
                foreach (Match tm in tokens)
                {
                    string tok = tm.Value;
                    bool isSpace = string.IsNullOrWhiteSpace(tok);
                    if (isSpace && curX == indentX) continue; // drop leading space on wrapped line

                    int tw = MeasureTextWidth(tok, f);
                    if (!isSpace && curX > indentX && curX + tw > availRight)
                    {
                        curX = indentX;
                        curY += lineH;
                    }

                    if (!isSpace && tw > availRight - indentX)
                    {
                        // Break very long unbroken token (URL/path)
                        int pos = 0;
                        while (pos < tok.Length)
                        {
                            int take = FitCharCount(tok.Substring(pos), f, Math.Max(30, availRight - curX));
                            if (take < 1) take = 1;
                            string part = tok.Substring(pos, take);
                            int pw = MeasureTextWidth(part, f);
                            doc.Runs.Add(new Run { Text = part, Kind = kind, X = curX, Y = curY, W = pw, H = lineH });
                            curX += pw;
                            if (curX - indentX > maxLineW) maxLineW = curX - indentX;
                            pos += take;
                            if (pos < tok.Length) { curX = indentX; curY += lineH; }
                        }
                        continue;
                    }

                    doc.Runs.Add(new Run { Text = tok, Kind = kind, X = curX, Y = curY, W = tw, H = lineH });
                    curX += tw;
                    if (!isSpace && (curX - indentX) > maxLineW) maxLineW = curX - indentX;
                }
            }

            return curY + lineH;
        }

        private static int FitCharCount(string s, Font f, int maxW)
        {
            int lo = 1, hi = s.Length, best = 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                int w = MeasureTextWidth(s.Substring(0, mid), f);
                if (w <= maxW) { best = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            return best;
        }

        private static Font FontForKind(int kind)
        {
            if (kind == 1) return FontBold;
            if (kind == 2) return FontCode;
            if (kind == 3) return FontH1;
            if (kind == 4) return FontH2;
            return FontBody;
        }

        private static int MeasureTextWidth(string s, Font f)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            // TextRenderer trims trailing spaces unless measured with a sentinel
            if (s.EndsWith(" "))
            {
                int withSent = TextRenderer.MeasureText(s + "|", f, new Size(4000, 100), MeasureFlags).Width;
                int sentOnly = TextRenderer.MeasureText("|", f, new Size(4000, 100), MeasureFlags).Width;
                return Math.Max(3, withSent - sentOnly);
            }
            return TextRenderer.MeasureText(s, f, new Size(4000, 100), MeasureFlags).Width;
        }

        public static void Paint(Graphics g, LayoutDoc doc, int originX, int originY, bool showStreamCursor, bool cursorOn)
        {
            if (doc == null) return;

            // Markers (bullets, numbers, heading underlines, HR)
            foreach (var m in doc.Markers)
            {
                if (m.Kind == 1)
                {
                    using (var br = new SolidBrush(m.Color))
                        g.FillEllipse(br, originX + m.X, originY + m.Y, 5, 5);
                }
                else if (m.Kind == 2)
                {
                    TextRenderer.DrawText(g, m.Label, FontBold, new Rectangle(originX + m.X, originY + m.Y, m.W, 20), m.Color,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
                else if (m.Kind == 3 || m.Kind == 4)
                {
                    using (var pen = new Pen(m.Color, 1))
                        g.DrawLine(pen, originX + m.X, originY + m.Y, originX + m.X + m.W, originY + m.Y);
                }
            }

            // Styled runs
            foreach (var r in doc.Runs)
            {
                int rx = originX + r.X;
                int ry = originY + r.Y;
                if (r.Kind == 2)
                {
                    var chipRect = new Rectangle(rx, ry + 1, r.W, r.H - 2);
                    using (var bg = new SolidBrush(Color.FromArgb(38, 40, 48)))
                        g.FillRectangle(bg, chipRect);
                    using (var pen = new Pen(Color.FromArgb(66, 70, 84), 1))
                        g.DrawRectangle(pen, chipRect.X, chipRect.Y, chipRect.Width - 1, chipRect.Height - 1);
                    TextRenderer.DrawText(g, r.Text, FontCode, new Rectangle(rx + 5, ry, r.W - 8, r.H), Color.FromArgb(148, 214, 255),
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
                else
                {
                    Font f = FontForKind(r.Kind);
                    Color col = (r.Kind == 0) ? Color.FromArgb(228, 228, 232) : Color.White;
                    TextRenderer.DrawText(g, r.Text, f, new Rectangle(rx, ry, r.W + 6, r.H), col,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }

            // Blinking crimson streaming cursor
            if (showStreamCursor && cursorOn)
            {
                using (var cbr = new SolidBrush(Theme.AmdRed))
                    g.FillRectangle(cbr, originX + doc.LastCursorX, originY + doc.LastCursorY, 3, doc.LastCursorH);
            }
        }
    }

    // =========================================================================
    // Modern Animated Chat Bubble Feed + Rich Markdown + Streaming + Activity Cards
    // =========================================================================
    internal sealed class ChatFeedControl : Control
    {
        private sealed class LayoutBlock
        {
            public UiChatEntry Entry;
            public Rectangle Rect;
            public RichMdRenderer.LayoutDoc MdDoc;
            public bool IsStreaming;
        }

        private sealed class QuickCard
        {
            public string LblKey, PromptKey;
            public Rectangle Rect;
        }

        private List<UiChatEntry> _entries = new List<UiChatEntry>();
        private readonly List<LayoutBlock> _blocks = new List<LayoutBlock>();
        private readonly List<QuickCard> _quickCards = new List<QuickCard>();
        private readonly System.Windows.Forms.Timer _animTimer;

        private int _scrollY = 0;
        private int _contentH = 0;
        private bool _stickToBottom = true;
        private bool _draggingThumb = false;
        private int _dragStartY = 0;
        private int _dragStartScroll = 0;
        private int _hoverQuickIdx = -1;

        private bool _isThinking = false;
        private string _thinkingLabel = "";
        private float _animTick = 0f;

        public bool IsRu = true;
        public event Action<string> QuickPromptClicked;
        public event Action<string> TextCopied;

        public ChatFeedControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(16, 16, 18);

            _quickCards.Add(new QuickCard { LblKey = "q1_lbl", PromptKey = "q1_prompt" });
            _quickCards.Add(new QuickCard { LblKey = "q2_lbl", PromptKey = "q2_prompt" });
            _quickCards.Add(new QuickCard { LblKey = "q3_lbl", PromptKey = "q3_prompt" });
            _quickCards.Add(new QuickCard { LblKey = "q4_lbl", PromptKey = "q4_prompt" });
            _quickCards.Add(new QuickCard { LblKey = "q5_lbl", PromptKey = "q5_prompt" });

            _animTimer = new System.Windows.Forms.Timer { Interval = 25 }; // 40 fps smooth animations & streaming
            _animTimer.Tick += OnAnimTick;
            _animTimer.Start();
        }

        public void SetEntries(List<UiChatEntry> entries, bool scrollBottom = true)
        {
            _entries = entries ?? new List<UiChatEntry>();
            _stickToBottom = scrollBottom;
            RebuildLayout();
            if (scrollBottom) ScrollToBottom();
            Invalidate();
        }

        public void SetThinking(bool thinking, string label = "")
        {
            _isThinking = thinking;
            _thinkingLabel = label ?? "";
            RebuildLayout();
            if (_stickToBottom) ScrollToBottom();
            Invalidate();
        }

        public void NotifyEntriesChanged(bool scrollBottom = true)
        {
            RebuildLayout();
            if (scrollBottom || _stickToBottom) ScrollToBottom();
            Invalidate();
        }

        public void ScrollToBottom()
        {
            int maxScroll = Math.Max(0, _contentH - Height);
            _scrollY = maxScroll;
            _stickToBottom = true;
            Invalidate();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            if (!Visible) return;
            bool needPaint = false;
            bool needRelayout = false;

            _animTick += 0.16f;
            if (_animTick > 10000f) _animTick = 0f;

            if (_isThinking) needPaint = true;

            for (int i = 0; i < _entries.Count; i++)
            {
                var en = _entries[i];
                if (en.AnimProgress < 1.0f)
                {
                    en.AnimProgress = Math.Min(1.0f, en.AnimProgress + 0.13f);
                    needPaint = true;
                }
                if (en.Kind == "activity" && en.Status == "running")
                {
                    needPaint = true;
                }
                if (en.Kind == "assistant" && !string.IsNullOrEmpty(en.Text) && en.VisibleChars < en.Text.Length)
                {
                    // Adaptive smooth streaming speed: ~5–14 chars per 25ms frame (~200–550 chars/sec)
                    int step = Math.Max(5, Math.Min(16, en.Text.Length / 75));
                    en.VisibleChars = Math.Min(en.Text.Length, en.VisibleChars + step);
                    if (en.VisibleChars >= en.Text.Length) en.VisibleChars = int.MaxValue;
                    needRelayout = true;
                    needPaint = true;
                }
            }

            if (needRelayout)
            {
                bool wasAtBottom = _stickToBottom;
                RebuildLayout();
                if (wasAtBottom) ScrollToBottom();
            }
            if (needPaint) Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RebuildLayout();
            if (_stickToBottom) ScrollToBottom();
            Invalidate();
        }

        private static Color AccentForEntry(UiChatEntry en)
        {
            if (en.Kind == "user") return Theme.AmdRed;
            if (en.Status == "resolved") return Theme.OkGreen;
            if (en.Status == "not_driver") return Theme.WarnAmber;
            return Theme.AmdRed;
        }

        private void RebuildLayout()
        {
            _blocks.Clear();
            int availW = Math.Max(200, Width - 14);

            if (_entries.Count == 0 && !_isThinking)
            {
                int cardW = Math.Min(340, Math.Max(220, (availW - 52) / 2));
                int cardH = 40;
                int gapX = 12, gapY = 10;
                int startX = Math.Max(16, (availW - (cardW * 2 + gapX)) / 2);
                int heroBaseY = Math.Max(18, Math.Min(110, (Height - 310) / 2));
                int startY = heroBaseY + 124;
                for (int i = 0; i < _quickCards.Count; i++)
                {
                    int col = i % 2;
                    int row = i / 2;
                    if (i == _quickCards.Count - 1 && _quickCards.Count % 2 == 1)
                        _quickCards[i].Rect = new Rectangle(startX, startY + row * (cardH + gapY), cardW * 2 + gapX, cardH);
                    else
                        _quickCards[i].Rect = new Rectangle(startX + col * (cardW + gapX), startY + row * (cardH + gapY), cardW, cardH);
                }
                _contentH = Height;
                _scrollY = 0;
                return;
            }

            int y = 14;
            int padX = 14;

            for (int i = 0; i < _entries.Count; i++)
            {
                var en = _entries[i];
                int maxBubbleW = (en.Kind == "user") ? (int)(availW * 0.72) : (int)(availW * 0.89);
                maxBubbleW = Math.Max(180, maxBubbleW);

                if (en.Kind == "activity")
                {
                    int h = 38 + Math.Max(1, en.Steps.Count) * 22 + (en.Status == "running" ? 8 : 4);
                    _blocks.Add(new LayoutBlock { Entry = en, Rect = new Rectangle(padX, y, Math.Min(470, maxBubbleW), h) });
                    y += h + 10;
                    continue;
                }

                string full = en.Text ?? "";
                bool streaming = (en.Kind == "assistant" && en.VisibleChars < full.Length);
                string visibleTxt = streaming ? full.Substring(0, Math.Max(1, en.VisibleChars)) : full;

                var md = RichMdRenderer.Layout(visibleTxt, maxBubbleW - 30, AccentForEntry(en));
                int headerH = string.IsNullOrEmpty(en.Title) ? 0 : 24;
                int bubbleW = Math.Min(maxBubbleW, Math.Max(155, md.MaxUsedWidth + 32));
                if (!string.IsNullOrEmpty(en.Title))
                {
                    Size titleSz = TextRenderer.MeasureText(en.Title, Theme.FontSection, new Size(maxBubbleW - 30, 30), TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                    bubbleW = Math.Min(maxBubbleW, Math.Max(bubbleW, titleSz.Width + 76));
                }
                int bubbleH = headerH + md.TotalHeight + 22;
                int x = (en.Kind == "user") ? (availW - padX - bubbleW) : padX;

                _blocks.Add(new LayoutBlock { Entry = en, Rect = new Rectangle(x, y, bubbleW, bubbleH), MdDoc = md, IsStreaming = streaming });
                y += bubbleH + 11;
            }

            if (_isThinking) y += 44;

            _contentH = y + 12;
            ClampScroll();
        }

        private void ClampScroll()
        {
            int maxScroll = Math.Max(0, _contentH - Height);
            if (_scrollY < 0) _scrollY = 0;
            if (_scrollY > maxScroll) _scrollY = maxScroll;
            _stickToBottom = (maxScroll == 0 || _scrollY >= maxScroll - 24);
        }

        private Rectangle GetThumbRect()
        {
            if (_contentH <= Height) return Rectangle.Empty;
            int trackH = Height - 8;
            int thumbH = Math.Max(28, (int)((float)Height / _contentH * trackH));
            int maxScroll = Math.Max(1, _contentH - Height);
            int thumbY = 4 + (int)((float)_scrollY / maxScroll * (trackH - thumbH));
            return new Rectangle(Width - 8, thumbY, 5, thumbH);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            _scrollY -= Math.Sign(e.Delta) * 52;
            ClampScroll();
            Invalidate();
            base.OnMouseWheel(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_draggingThumb)
            {
                int maxScroll = Math.Max(1, _contentH - Height);
                var tr = GetThumbRect();
                int trackSpan = Math.Max(1, Height - 8 - tr.Height);
                int dy = e.Y - _dragStartY;
                _scrollY = _dragStartScroll + (int)((float)dy / trackSpan * maxScroll);
                ClampScroll();
                Invalidate();
                return;
            }

            if (_entries.Count == 0 && !_isThinking)
            {
                int h = -1;
                for (int i = 0; i < _quickCards.Count; i++)
                    if (_quickCards[i].Rect.Contains(e.Location)) { h = i; break; }
                if (h != _hoverQuickIdx)
                {
                    _hoverQuickIdx = h;
                    Cursor = (h >= 0) ? Cursors.Hand : Cursors.Default;
                    Invalidate();
                }
            }
            else if (_hoverQuickIdx != -1)
            {
                _hoverQuickIdx = -1;
                Cursor = Cursors.Default;
            }

            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (e.Button == MouseButtons.Left)
            {
                var tr = GetThumbRect();
                if (!tr.IsEmpty && e.X >= Width - 14)
                {
                    _draggingThumb = true;
                    _dragStartY = e.Y;
                    _dragStartScroll = _scrollY;
                    Capture = true;
                    return;
                }

                if (_entries.Count == 0 && !_isThinking)
                {
                    for (int i = 0; i < _quickCards.Count; i++)
                    {
                        if (_quickCards[i].Rect.Contains(e.Location))
                        {
                            string p = SLoc.T(_quickCards[i].PromptKey);
                            if (QuickPromptClicked != null) QuickPromptClicked(p);
                            return;
                        }
                    }
                }
                else
                {
                    // Click on a streaming bubble immediately completes reveal
                    Point logical = new Point(e.X, e.Y + _scrollY);
                    foreach (var b in _blocks)
                    {
                        if (b.IsStreaming && b.Rect.Contains(logical))
                        {
                            b.Entry.VisibleChars = int.MaxValue;
                            NotifyEntriesChanged(false);
                            return;
                        }
                    }
                }
            }
            else if (e.Button == MouseButtons.Right && _blocks.Count > 0)
            {
                Point logical = new Point(e.X, e.Y + _scrollY);
                foreach (var b in _blocks)
                {
                    if (b.Rect.Contains(logical) && !string.IsNullOrWhiteSpace(b.Entry.Text))
                    {
                        string copyText = b.Entry.Text;
                        var menu = new ContextMenuStrip { BackColor = Theme.BgPanel, ForeColor = Theme.TextPrimary, ShowImageMargin = false };
                        menu.Items.Add(SLoc.T("copy_msg"), null, (ms, me) =>
                        {
                            try
                            {
                                Clipboard.SetText(copyText);
                                if (TextCopied != null) TextCopied(SLoc.T("copied_body"));
                            }
                            catch { }
                        });
                        menu.Show(this, e.Location);
                        break;
                    }
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_draggingThumb) { _draggingThumb = false; Capture = false; }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_entries.Count == 0 && !_isThinking)
            {
                PaintWelcomeHero(g);
                return;
            }

            bool cursorOn = ((int)(_animTick * 1.4f) % 2) == 0;

            foreach (var blk in _blocks)
            {
                var r = blk.Rect;
                r.Y -= _scrollY;
                if (r.Bottom < -20 || r.Top > Height + 20) continue;

                float prog = blk.Entry.AnimProgress;
                float ease = 1f - (1f - prog) * (1f - prog);
                r.Y += (int)((1f - ease) * 14f);

                if (blk.Entry.Kind == "activity")
                    PaintActivityCard(g, blk.Entry, r);
                else
                    PaintMessageBubble(g, blk, r, cursorOn);
            }

            if (_isThinking)
            {
                int ty = (_blocks.Count > 0 ? (_blocks[_blocks.Count - 1].Rect.Bottom + 10) : 14) - _scrollY;
                PaintTypingBubble(g, new Rectangle(14, ty, 260, 34));
            }

            var thumb = GetThumbRect();
            if (!thumb.IsEmpty)
            {
                using (var br = new SolidBrush(_draggingThumb ? Theme.AmdRed : Color.FromArgb(72, 72, 78)))
                    g.FillRectangle(br, thumb);
            }
        }

        private void PaintWelcomeHero(Graphics g)
        {
            int cx = (Width - 10) / 2;
            int heroBaseY = Math.Max(18, Math.Min(110, (Height - 310) / 2));
            var badgeRect = new Rectangle(cx - 22, heroBaseY + 2, 44, 44);
            using (var br = new SolidBrush(Theme.AmdRed))
                g.FillRectangle(br, badgeRect);
            using (var wb = new SolidBrush(Color.White))
            {
                int by = heroBaseY + 2;
                Point[] tr = { new Point(cx - 8, by + 12), new Point(cx + 10, by + 12), new Point(cx + 10, by + 30), new Point(cx + 4, by + 24), new Point(cx + 4, by + 18), new Point(cx - 2, by + 18) };
                Point[] bl = { new Point(cx - 9, by + 20), new Point(cx - 2, by + 20), new Point(cx - 2, by + 25), new Point(cx + 3, by + 25), new Point(cx + 3, by + 31), new Point(cx - 9, by + 31) };
                g.FillPolygon(wb, tr);
                g.FillPolygon(wb, bl);
            }

            string h1 = SLoc.T("hero_title");
            string sub = SLoc.T("hero_sub");

            TextRenderer.DrawText(g, h1, Theme.FontTitle, new Rectangle(20, heroBaseY + 56, Width - 40, 26), Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, sub, Theme.FontSmall, new Rectangle(24, heroBaseY + 84, Width - 48, 36), Theme.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);

            for (int i = 0; i < _quickCards.Count; i++)
            {
                var qc = _quickCards[i];
                bool hov = (i == _hoverQuickIdx);
                using (var br = new SolidBrush(hov ? Color.FromArgb(42, 22, 24) : Color.FromArgb(26, 26, 28)))
                    g.FillRectangle(br, qc.Rect);
                using (var pen = new Pen(hov ? Theme.AmdRed : Color.FromArgb(52, 52, 56), 1))
                    g.DrawRectangle(pen, qc.Rect.X, qc.Rect.Y, qc.Rect.Width - 1, qc.Rect.Height - 1);
                if (hov)
                    using (var ab = new SolidBrush(Theme.AmdRed))
                        g.FillRectangle(ab, qc.Rect.X, qc.Rect.Y, 3, qc.Rect.Height);

                string lbl = SLoc.T(qc.LblKey);
                TextRenderer.DrawText(g, lbl, Theme.FontBody, new Rectangle(qc.Rect.X + 12, qc.Rect.Y, qc.Rect.Width - 20, qc.Rect.Height),
                    hov ? Color.White : Theme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private void PaintMessageBubble(Graphics g, LayoutBlock blk, Rectangle r, bool cursorOn)
        {
            var en = blk.Entry;
            bool isUser = (en.Kind == "user");
            Color bg = isUser ? Color.FromArgb(44, 23, 25) : Color.FromArgb(27, 28, 32);
            Color border = isUser ? Color.FromArgb(104, 34, 39) : Color.FromArgb(48, 50, 56);
            Color accent = Color.Empty;

            if (!isUser)
            {
                if (en.Status == "resolved") { accent = Theme.OkGreen; bg = Color.FromArgb(20, 31, 25); border = Color.FromArgb(42, 86, 56); }
                else if (en.Status == "not_driver") { accent = Theme.WarnAmber; bg = Color.FromArgb(35, 30, 20); border = Color.FromArgb(98, 78, 34); }
                else if (en.Status == "escalate_driver" || en.Status == "error") { accent = Theme.AmdRed; bg = Color.FromArgb(38, 22, 24); border = Color.FromArgb(110, 36, 40); }
                else { accent = Theme.AmdRed; }
            }

            using (var br = new SolidBrush(bg))
                g.FillRectangle(br, r);
            using (var pen = new Pen(border, 1))
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            if (!accent.IsEmpty)
                using (var ab = new SolidBrush(accent))
                    g.FillRectangle(ab, r.X, r.Y, 3, r.Height);

            int textY = r.Y + 10;
            if (!string.IsNullOrEmpty(en.Title))
            {
                Color titleCol = isUser ? Color.FromArgb(255, 185, 188) : (accent.IsEmpty ? Theme.AmdRed : accent);
                int tx = r.X + 15;
                if (!isUser && !accent.IsEmpty)
                {
                    using (var dbr = new SolidBrush(accent))
                        g.FillEllipse(dbr, tx, textY + 5, 6, 6);
                    tx += 12;
                }
                TextRenderer.DrawText(g, en.Title, Theme.FontSection, new Rectangle(tx, textY, r.Right - tx - 54, 18), titleCol,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
                if (!string.IsNullOrEmpty(en.Timestamp))
                    TextRenderer.DrawText(g, en.Timestamp, Theme.FontSmall, new Rectangle(r.Right - 52, textY, 42, 18), Theme.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                textY += 23;
            }

            RichMdRenderer.Paint(g, blk.MdDoc, r.X + 15, textY, blk.IsStreaming, cursorOn);
        }

        private void PaintActivityCard(Graphics g, UiChatEntry en, Rectangle r)
        {
            bool running = (en.Status == "running");
            using (var br = new SolidBrush(Color.FromArgb(22, 22, 25)))
                g.FillRectangle(br, r);
            using (var pen = new Pen(running ? Color.FromArgb(88, 36, 40) : Color.FromArgb(46, 56, 48), 1))
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (var ab = new SolidBrush(running ? Theme.AmdRed : Theme.OkGreen))
                g.FillRectangle(ab, r.X, r.Y, 3, r.Height);

            if (running)
            {
                float angle = (_animTick * 42f) % 360f;
                using (var spPen = new Pen(Theme.AmdRed, 2.2f))
                    g.DrawArc(spPen, r.X + 12, r.Y + 9, 13, 13, angle, 240f);
            }
            else
            {
                using (var okPen = new Pen(Theme.OkGreen, 2.0f))
                {
                    g.DrawLine(okPen, r.X + 13, r.Y + 16, r.X + 17, r.Y + 20);
                    g.DrawLine(okPen, r.X + 17, r.Y + 20, r.X + 24, r.Y + 11);
                }
            }

            string hdr = !string.IsNullOrEmpty(en.Title) ? en.Title : (running ? SLoc.T("running_diag") : SLoc.T("diag_done"));
            TextRenderer.DrawText(g, hdr, Theme.FontBodyBold, new Rectangle(r.X + 32, r.Y + 6, r.Width - 44, 20),
                running ? Color.White : Theme.OkGreen, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            int sy = r.Y + 30;
            for (int i = 0; i < en.Steps.Count; i++)
            {
                string raw = en.Steps[i] ?? "";
                string st = "OK", label = raw;
                int pipe = raw.IndexOf('|');
                if (pipe > 0) { st = raw.Substring(0, pipe); label = raw.Substring(pipe + 1); }

                Color ic = Theme.OkGreen;
                string mark = "✓";
                if (st == "RUN") { ic = Theme.WarnAmber; mark = "●"; }
                else if (st == "ERR") { ic = Theme.AmdRed; mark = "!"; }

                TextRenderer.DrawText(g, mark, Theme.FontBodyBold, new Rectangle(r.X + 14, sy, 16, 20), ic, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, label, Theme.FontSmall, new Rectangle(r.X + 32, sy, r.Width - 42, 20),
                    st == "RUN" ? Theme.TextPrimary : Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                sy += 22;
            }

            if (running)
            {
                int barY = r.Bottom - 3;
                using (var tbr = new SolidBrush(Color.FromArgb(40, 40, 44)))
                    g.FillRectangle(tbr, r.X + 3, barY, r.Width - 4, 2);
                int segW = Math.Max(40, (r.Width - 4) / 3);
                float pos = (float)((Math.Sin(_animTick * 0.45f) + 1.0) * 0.5);
                int bx = r.X + 3 + (int)(pos * (r.Width - 4 - segW));
                using (var abr = new SolidBrush(Theme.AmdRed))
                    g.FillRectangle(abr, bx, barY, segW, 2);
            }
        }

        private void PaintTypingBubble(Graphics g, Rectangle r)
        {
            using (var br = new SolidBrush(Color.FromArgb(26, 26, 29)))
                g.FillRectangle(br, r);
            using (var pen = new Pen(Color.FromArgb(48, 48, 54), 1))
                g.DrawRectangle(pen, r.X, r.Y, r.Width - 1, r.Height - 1);
            using (var ab = new SolidBrush(Theme.AmdRed))
                g.FillRectangle(ab, r.X, r.Y, 3, r.Height);

            for (int i = 0; i < 3; i++)
            {
                float wave = (float)Math.Sin(_animTick * 1.15f - i * 0.9f);
                int dy = (int)(-wave * 3.5f);
                int alpha = 110 + (int)((wave + 1f) * 72f);
                using (var dbr = new SolidBrush(Color.FromArgb(Math.Max(70, Math.Min(255, alpha)), Theme.AmdRed)))
                    g.FillEllipse(dbr, r.X + 16 + i * 11, r.Y + 14 + dy, 6, 6);
            }

            string lbl = string.IsNullOrWhiteSpace(_thinkingLabel) ? SLoc.T("thinking") : _thinkingLabel;
            TextRenderer.DrawText(g, lbl, Theme.FontSmall, new Rectangle(r.X + 56, r.Y, r.Width - 64, r.Height),
                Theme.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _animTimer != null) _animTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    // =========================================================================
    // Privacy & Open-Source Proof Modal (Live Payload Inspector + GitHub Links)
    // =========================================================================
    internal sealed class SupportPrivacyDialog : Form
    {
        public SupportPrivacyDialog()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition   = FormStartPosition.CenterParent;
            Size            = new Size(660, 490);
            BackColor       = Theme.BgWindow;
            ForeColor       = Theme.TextPrimary;
            Font            = Theme.FontBody;
            ShowInTaskbar   = false;
            DoubleBuffered  = true;

            var hdr = new Panel { Location = new Point(1, 1), Size = new Size(Width - 2, 42), BackColor = Theme.BgHeader };
            hdr.Controls.Add(new Label
            {
                Text      = SLoc.T("privacy_title"),
                Font      = Theme.FontSection,
                ForeColor = Color.White,
                Location  = new Point(16, 12),
                AutoSize  = true,
                UseMnemonic = false
            });
            var btnX = new Button
            {
                Text = "×", Location = new Point(Width - 44, 0), Size = new Size(42, 41),
                FlatStyle = FlatStyle.Flat, BackColor = Theme.BgHeader, ForeColor = Theme.TextPrimary,
                Font = new Font("Segoe UI", 12f, FontStyle.Regular), Cursor = Cursors.Hand
            };
            btnX.FlatAppearance.BorderSize = 0;
            btnX.Click += (s, e) => Close();
            hdr.Controls.Add(btnX);
            Controls.Add(hdr);

            var cardInfo = new SharpPanel { Location = new Point(18, 54), Size = new Size(624, 178), LeftAccent = Theme.OkGreen };
            cardInfo.Controls.Add(new Label
            {
                Text = SLoc.T("privacy_sub"), Font = Theme.FontBodyBold, ForeColor = Color.White,
                Location = new Point(14, 10), Size = new Size(596, 20), UseMnemonic = false
            });
            cardInfo.Controls.Add(new Label
            {
                Text = SLoc.T("privacy_b1") + "\r\n\r\n" + SLoc.T("privacy_b2") + "\r\n\r\n" + SLoc.T("privacy_b3"),
                Font = Theme.FontSmall, ForeColor = Theme.TextSecondary,
                Location = new Point(14, 34), Size = new Size(596, 136), UseMnemonic = false
            });
            Controls.Add(cardInfo);

            var btnSrv = new FlatButton { Text = SLoc.T("privacy_open_srv"), IsPrimary = true, Location = new Point(18, 242), Size = new Size(304, 34) };
            btnSrv.Click += (s, e) => OpenUrl("https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/blob/main/Vercel-Log-Relay/api/ai-support.js");
            var btnCli = new FlatButton { Text = SLoc.T("privacy_open_cli"), IsPrimary = false, Location = new Point(338, 242), Size = new Size(304, 34) };
            btnCli.Click += (s, e) => OpenUrl("https://github.com/Ex1ze4456/AMD-BC160-Driver-All-in-One/blob/main/Tray/BC160_AiSupport.cs");
            Controls.Add(btnSrv);
            Controls.Add(btnCli);

            Controls.Add(new Label
            {
                Text = SLoc.T("privacy_last_req"), Font = Theme.FontSection, ForeColor = Theme.TextSecondary,
                Location = new Point(18, 286), Size = new Size(624, 18), UseMnemonic = false
            });

            var payloadBox = new SharpPanel { Location = new Point(18, 308), Size = new Size(624, 124), BackColor = Theme.BgInput };
            string previewText;
            if (!string.IsNullOrWhiteSpace(AiSupportClient.LastSentJsonPreview))
            {
                previewText = "POST " + AiSupportClient.LastSentEndpoint + " -> https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent\r\n" +
                              "--------------------------------------------------------------------------------\r\n" +
                              AiSupportClient.LastSentJsonPreview;
            }
            else
            {
                previewText = "Endpoint: https://bc160-log-relay.vercel.app/api/ai-support -> https://generativelanguage.googleapis.com\r\n\r\n" +
                              SLoc.T("privacy_no_req");
            }
            var tb = new TextBox
            {
                Location = new Point(8, 6), Size = new Size(608, 112),
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Theme.BgInput, ForeColor = Color.FromArgb(160, 215, 250),
                BorderStyle = BorderStyle.None, Font = Theme.FontMono, Text = previewText
            };
            payloadBox.Controls.Add(tb);
            Controls.Add(payloadBox);

            var btnClose = new FlatButton { Text = SLoc.T("privacy_close"), IsPrimary = false, Location = new Point(512, 444), Size = new Size(130, 32) };
            btnClose.Click += (s, e) => Close();
            Controls.Add(btnClose);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Theme.BorderLight, 1))
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }

        private static void OpenUrl(string url)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { }
        }
    }
}
