using System;
using System.Drawing;
using System.Windows.Forms;

namespace fitness_home.Helpers
{
    /// <summary>
    /// Applies the FitnessHome obsidian-and-lime dark styling to WinForms DataGridView controls.
    /// </summary>
    internal static class DarkGridStyle
    {
        public static void Apply(DataGridView grid)
        {
            if (grid == null)
            {
                return;
            }

            grid.BackgroundColor = Color.FromArgb(37, 37, 37);
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.GridColor = Color.FromArgb(55, 55, 55);
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ShowCellToolTips = true;
            grid.RowTemplate.Height = 38;

            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersHeight = 42;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(24, 24, 24),
                ForeColor = Color.FromArgb(161, 210, 0),
                Font = new Font("Noto Sans", 10F, FontStyle.Bold),
                SelectionBackColor = Color.FromArgb(24, 24, 24),
                SelectionForeColor = Color.FromArgb(161, 210, 0),
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(37, 37, 37),
                ForeColor = Color.White,
                Font = new Font("Noto Sans", 9.5F, FontStyle.Regular),
                SelectionBackColor = Color.FromArgb(58, 66, 36),
                SelectionForeColor = Color.White,
                Padding = new Padding(8, 0, 8, 0)
            };

            grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(43, 43, 43),
                ForeColor = Color.White,
                SelectionBackColor = Color.FromArgb(58, 66, 36),
                SelectionForeColor = Color.White
            };

            VerticalScrollHelper.ApplyDarkScrollbars(grid);
        }

        public static void ApplyColumnWeights(
            DataGridView grid,
            params (string ColumnName, float FillWeight, int MinWidth)[] weights)
        {
            if (grid == null || weights == null || weights.Length == 0)
            {
                return;
            }

            foreach ((string columnName, float fillWeight, int minWidth) in weights)
            {
                DataGridViewColumn target = FindColumn(grid, columnName);
                if (target == null)
                {
                    continue;
                }

                target.FillWeight = Math.Max(1F, fillWeight);
                target.MinimumWidth = Math.Max(20, minWidth);
            }
        }

        private static DataGridViewColumn FindColumn(DataGridView grid, string columnName)
        {
            if (grid.Columns.Contains(columnName))
            {
                return grid.Columns[columnName];
            }

            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (string.Equals(col.DataPropertyName, columnName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(col.HeaderText, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return col;
                }
            }

            return null;
        }
    }
}
