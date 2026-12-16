using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FitnessHome.Core.Contracts;
using FitnessHome.Core.Enums;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Adds a Development-only "Use a demo card" picker row to payment card tables.
    /// </summary>
    internal static class DemoCardPicker
    {
        private const string LinkName = "link_use_demo_card";
        private const float RowHeight = 36F;
        private static readonly Color LimeAccent = Color.FromArgb(161, 210, 0);
        private static readonly Color LimeHover = Color.FromArgb(193, 232, 62);
        private static readonly Color MenuSurface = Color.FromArgb(36, 36, 36);
        private static readonly Color MenuHover = Color.FromArgb(54, 54, 54);
        private static readonly Color MenuBorder = Color.FromArgb(74, 74, 74);

        public static void AddToCardTable(
            TableLayoutPanel table,
            IReadOnlyList<DemoCard> cards,
            Action<DemoCard> fillCard,
            bool growTable)
        {
            if (table == null || fillCard == null || cards == null || cards.Count == 0)
            {
                return;
            }

            if (table.Controls.OfType<LinkLabel>().Any(link => link.Name == LinkName))
            {
                return;
            }

            LinkLabel link = CreatePickerLink(cards, fillCard);

            table.SuspendLayout();
            try
            {
                table.RowCount += 1;
                table.RowStyles.Add(new RowStyle(SizeType.Absolute, RowHeight));
                if (growTable)
                {
                    table.Height += (int)RowHeight;
                }

                table.Controls.Add(link, 0, table.RowCount - 1);
                table.SetColumnSpan(link, table.ColumnCount);
            }
            finally
            {
                table.ResumeLayout(true);
            }
        }

        private static LinkLabel CreatePickerLink(IReadOnlyList<DemoCard> cards, Action<DemoCard> fillCard)
        {
            Font linkFont = new Font("Noto Sans", 10F, FontStyle.Regular);
            Font menuFont = new Font("Noto Sans", 10F, FontStyle.Regular);

            ContextMenuStrip menu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                BackColor = MenuSurface,
                ForeColor = Color.White,
                Font = menuFont,
                Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable())
            };

            foreach (DemoCard card in cards)
            {
                DemoCard captured = card;
                ToolStripMenuItem item = new ToolStripMenuItem(FormatCardLabel(captured))
                {
                    BackColor = MenuSurface,
                    ForeColor = Color.White
                };
                item.Click += (_, _) => fillCard(captured);
                menu.Items.Add(item);
            }

            LinkLabel link = new LinkLabel
            {
                Name = LinkName,
                Text = "Use a demo card",
                AutoSize = true,
                Dock = DockStyle.Left,
                Padding = new Padding(0, 8, 0, 0),
                Margin = new Padding(4, 0, 0, 0),
                Font = linkFont,
                LinkColor = LimeAccent,
                ActiveLinkColor = LimeHover,
                VisitedLinkColor = LimeAccent,
                LinkBehavior = LinkBehavior.HoverUnderline,
                TabStop = true
            };

            AppFontRegistry.ApplyToTree(link);
            link.LinkClicked += (_, _) => menu.Show(link, new Point(0, link.Height));
            link.Disposed += (_, _) =>
            {
                menu.Dispose();
                menuFont.Dispose();
                if (link.Font != null && !ReferenceEquals(link.Font, linkFont))
                {
                    link.Font.Dispose();
                }

                linkFont.Dispose();
            };

            return link;
        }

        private static string FormatCardLabel(DemoCard card)
        {
            string brand = card.Brand == PaymentMethod.MasterCard ? "MasterCard" : "Visa";
            string number = card.Details.CardNumber;
            string lastFour = number.Length >= 4 ? number[^4..] : number;
            return $"{brand}, {card.Details.CardHolder}, ending {lastFour}";
        }

        private sealed class DarkMenuColorTable : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => MenuSurface;
            public override Color MenuBorder => DemoCardPicker.MenuBorder;
            public override Color MenuItemBorder => DemoCardPicker.MenuBorder;
            public override Color MenuItemSelected => MenuHover;
            public override Color MenuItemSelectedGradientBegin => MenuHover;
            public override Color MenuItemSelectedGradientEnd => MenuHover;
            public override Color ImageMarginGradientBegin => MenuSurface;
            public override Color ImageMarginGradientMiddle => MenuSurface;
            public override Color ImageMarginGradientEnd => MenuSurface;
        }
    }
}
